#define AGORA_RTM

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Agora.Rtm;

namespace io.agora.rtm.demo
{
    public class RtmClientComponent : IRtmComponet
    {
        public Text TitleText;
        public InputField AppIdInput;
        public InputField UsernameInput;
        public InputField presenceTimeoutInput;
        public Toggle UseStringUid;

        private bool _showChecks;
        private string _reconnectTimeout = "0";
        private bool _ispPolicyEnabled;
        private string _parameters = "";
        private string _queryUserId = "";
        private int _pendingQueries;
        private Vector2 _checksScroll;

        // Keep the existing scenes/prefabs usable: this optional panel needs no new bindings.
        void OnGUI()
        {
            float width = Mathf.Min(360, Screen.width);
            GUILayout.BeginArea(new Rect(Screen.width - width, 0, width, _showChecks ? Mathf.Min(480, Screen.height) : 32), GUI.skin.box);
            _showChecks = GUILayout.Toggle(_showChecks, "RTM 2.3.1 checks");
            if (_showChecks)
            {
                _checksScroll = GUILayout.BeginScrollView(_checksScroll);
                GUILayout.Label("Set before Init (re-enter scene to change)");
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && RtmScene != null && RtmScene.RtmClient == null;
                GUILayout.Label("reconnectTimeout (seconds; 0 = keep retrying)");
                _reconnectTimeout = GUILayout.TextField(_reconnectTimeout);
                _ispPolicyEnabled = GUILayout.Toggle(_ispPolicyEnabled, "ispPolicyEnabled");
                GUILayout.Label("RtmConfig.parameters (optional JSON)");
                _parameters = GUILayout.TextArea(_parameters);
                GUI.enabled = previousEnabled;
                GUILayout.Label("User ID to query (login first)");
                _queryUserId = GUILayout.TextField(_queryUserId);
                GUI.enabled = previousEnabled && RtmScene != null && RtmScene.RtmClient != null;
                if (GUILayout.Button("GetUserOnlineStatusAsync")) QueryOnlineStatus();
                GUI.enabled = previousEnabled;
                GUILayout.Label("Pending queries: " + _pendingQueries + ". Results/events appear in the scene log.");
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }

        public async void QueryOnlineStatus()
        {
            if (RtmScene == null || RtmScene.RtmClient == null) return;
            string userId = _queryUserId.Trim();
            if (userId.Length == 0)
            {
                RtmScene.AddMessage("User ID to query is empty", Message.MessageType.Error);
                return;
            }
            var scene = RtmScene;
            var client = scene.RtmClient;
            _pendingQueries++;
            try
            {
                var result = await client.GetPresence().GetUserOnlineStatusAsync(userId);
                // A result from a destroyed/replaced scene must not update its UI.
                if (scene == null || scene.RtmClient != client) return;
                if (result.Status.Error)
                    scene.AddMessage("GetUserOnlineStatus userId:" + userId + " error:" + result.Status.ErrorCode, Message.MessageType.Error);
                else if (result.Response == null || result.Response.Status == null)
                    scene.AddMessage("GetUserOnlineStatus userId:" + userId + " missing response", Message.MessageType.Error);
                else
                    scene.AddMessage("GetUserOnlineStatus requested:" + userId + " userId:" + result.Response.Status.userId + " online:" + result.Response.Status.online, Message.MessageType.Info);
            }
            catch (System.Exception exception)
            {
                if (scene != null && scene.RtmClient == client)
                    scene.AddMessage("GetUserOnlineStatus userId:" + userId + " failed:" + exception.GetType().Name, Message.MessageType.Error);
            }
            finally { _pendingQueries--; }
        }

        void Start()
        {
            this.AppIdInput.text = RtmScene.InfoInput.appID;
            this.TitleText.text = "Rtm Client not init";
            this.TitleText.color = Color.red;
            this.presenceTimeoutInput.text = "30";
        }

        public void OnInit()
        {
            string appId = AppIdInput.text;
            if (RtmScene.RtmClient != null)
            {
                RtmScene.AddMessage("Client already initialized; re-enter the scene to change config", Message.MessageType.Error);
                return;
            }
            uint presenceTimeout;
            uint reconnectTimeout;
            if (!uint.TryParse(presenceTimeoutInput.text, out presenceTimeout) ||
                !uint.TryParse(_reconnectTimeout, out reconnectTimeout))
            {
                RtmScene.AddMessage("Timeout must be an unsigned integer in seconds", Message.MessageType.Error);
                return;
            }
            string username = UsernameInput.text;
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(appId))
            {
                RtmScene.AddMessage("We need a username and appId to init", Message.MessageType.Error);
                return;
            }

            RtmConfig config = new RtmConfig();
            config.appId = appId;
            config.userId = username;
            config.presenceTimeout = presenceTimeout;
            config.useStringUserId = this.UseStringUid.isOn;
            config.reconnectTimeout = reconnectTimeout;
            config.ispPolicyEnabled = _ispPolicyEnabled;
            config.parameters = _parameters;
            IRtmClient rtmClient = null;
            try
            {
                rtmClient = RtmClient.CreateAgoraRtmClient(config);
            }
            catch (RTMException e)
            {
                RtmScene.AddMessage("rtmClient.init error  ret:" + e.Status.ErrorCode, Message.MessageType.Error);
            }


            if (rtmClient != null)
            {
                //add observer
                rtmClient.OnLinkStateEvent += this.OnLinkStateEvent;
                rtmClient.OnMessageEvent += this.OnMessageEvent;
                rtmClient.OnPresenceEvent += this.OnPresenceEvent;
                rtmClient.OnTopicEvent += this.OnTopicEvent;
                rtmClient.OnStorageEvent += this.OnStorageEvent;
                rtmClient.OnLockEvent += this.OnLockEvent;
                rtmClient.OnConnectionStateChanged += this.OnConnectionStateChanged;
                rtmClient.OnTokenPrivilegeWillExpire += this.OnTokenPrivilegeWillExpire;
                rtmClient.OnTokenEvent += this.OnTokenEvent;

                RtmScene.AddMessage("RtmClient init success", Message.MessageType.Info);
                RtmScene.RtmClient = rtmClient;
                this.TitleText.text = "RtmClient initialized";
                this.TitleText.color = Color.green;
            }

        }

        public void OnLinkStateEvent(LinkStateEvent @event)
        {
            string str = string.Format("OnLinkStateEventHandler currentState:{0} previousState:{1} serviceType:{2} operation:{3} reason:{4} isResumed:{5} timestamp:{6}",
                @event.currentState, @event.previousState, @event.serviceType, @event.operation, @event.reason, @event.isResumed, @event.timestamp);
            RtmScene.AddMessage(str, Message.MessageType.Info);
            RtmScene.AddMessage("affectedChannels", Message.MessageType.Info);
            foreach (var channel in @event.affectedChannels)
            {
                RtmScene.AddMessage("--" + channel, Message.MessageType.Info);
            }
            RtmScene.AddMessage("unrestoredChannels", Message.MessageType.Info);
            foreach (var channel in @event.unrestoredChannels)
            {
                RtmScene.AddMessage("--" + channel, Message.MessageType.Info);
            }
        }

        public void OnMessageEvent(MessageEvent @event)
        {
            string str = string.Format("OnMessageEvent channelName:{0} channelTopic:{1} channelType:{2} publisher:{3} message:{4} customType:{5} timestamp:{6}",
              @event.channelName, @event.channelTopic, @event.channelType, @event.publisher, @event.message.GetData<string>(), @event.customType, @event.timestamp);
            RtmScene.AddMessage(str, Message.MessageType.Info);
        }

        public void OnPresenceEvent(PresenceEvent @event)
        {
            string str = string.Format("OnPresenceEvent: type:{0} channelType:{1} channelName:{2} publisher:{3} timestamp:{4} totalOccupancy:{5}",
                @event.type, @event.channelType, @event.channelName, @event.publisher, @event.timestamp, @event.totalOccupancy);
            RtmScene.AddMessage(str, Message.MessageType.Info);
        }

        public void OnStorageEvent(StorageEvent @event)
        {
            string str = string.Format("OnStorageEvent: channelType:{0} storageType:{1} eventType:{2} target:{3} timestamp:{4}",
                @event.channelType, @event.storageType, @event.eventType, @event.target, @event.timestamp);
            RtmScene.AddMessage(str, Message.MessageType.Info);
            if (@event.data != null)
            {
                DisplayRtmMetadata(@event.data);
            }
        }

        public void OnTopicEvent(TopicEvent @event)
        {
            string str = string.Format("OnTopicEvent: channelName:{0} publisher:{1} timestamp:{2}", @event.channelName, @event.publisher, @event.timestamp);
            RtmScene.AddMessage(str, Message.MessageType.Info);

            var topicInfoCount = @event.topicInfos == null ? 0 : @event.topicInfos.Length;
            if (topicInfoCount > 0)
            {
                for (var i = 0; i < topicInfoCount; i++)
                {
                    var topicInfo = @event.topicInfos[i];
                    var publisherCount = topicInfo.publishers == null ? 0 : topicInfo.publishers.Length;
                    string str1 = string.Format("|--topicInfo {0}: topic:{1} publisherCount:{2}", i, topicInfo.topic, publisherCount);
                    RtmScene.AddMessage(str1, Message.MessageType.Info);

                    if (publisherCount > 0)
                    {
                        for (var j = 0; j < publisherCount; j++)
                        {
                            var publisher = topicInfo.publishers[j];
                            string str2 = string.Format("  |--publisher {0}: userId:{1} meta:{2}", j, publisher.publisherUserId, publisher.publisherMeta);
                            RtmScene.AddMessage(str2, Message.MessageType.Info);
                        }
                    }
                }
            }
        }

        public void OnLockEvent(LockEvent @event)
        {
            var count = @event.lockDetailList == null ? 0 : @event.lockDetailList.Length;
            string info = string.Format("OnLockEvent channelType:{0}, eventType:{1}, channelName:{2}, count:{3} timestamp:{4}", @event.channelType, @event.eventType, @event.channelName, count, @event.timestamp);
            RtmScene.AddMessage(info, Message.MessageType.Info);

            if (count > 0)
            {
                for (var i = 0; i < count; i++)
                {
                    var detail = @event.lockDetailList[i];
                    string info2 = string.Format("lockDetailList lockName:{0}, owner:{1}, ttl:{2}", detail.lockName, detail.owner, detail.ttl);
                    RtmScene.AddMessage(info2, Message.MessageType.Info);
                }
            }

        }

        public void OnConnectionStateChanged(string channelName, RTM_CONNECTION_STATE state, RTM_CONNECTION_CHANGE_REASON reason)
        {
            string str1 = string.Format("OnConnectionStateChange channelName {0}: state:{1} reason:{2}", channelName, state, reason);
            RtmScene.AddMessage(str1, Message.MessageType.Info);
        }

        public void OnTokenPrivilegeWillExpire(string channelName)
        {
            string str1 = string.Format("OnTokenPrivilegeWillExpire channelName {0}", channelName);
            RtmScene.AddMessage(str1, Message.MessageType.Info);
        }

        public void OnTokenEvent(TokenEvent @event)
        {
            var resources = @event.affectedResources;
            var channels = resources == null ? null : resources.messageChannels;
            string names = channels == null || channels.channels == null ? "" : string.Join(",", channels.channels);
            RtmScene.AddMessage(string.Format("OnTokenEvent type:{0} reason:{1} timestamp:{2} messageChannels.count:{3} channels:{4}",
                @event.eventType, @event.reason, @event.timestamp, channels == null ? 0UL : channels.count, names), Message.MessageType.Info);
        }

        private void DisplayRtmMetadata(Agora.Rtm.Metadata data)
        {
            RtmScene.AddMessage("RtmMetadata.majorRevision:" + data.majorRevision, Message.MessageType.Info);
            if (data.items.Length > 0)
            {
                foreach (var item in data.items)
                {
                    RtmScene.AddMessage(string.Format("key:{0},value:{1},authorUserId:{2},revision:{3},updateTs:{4}", item.key, item.value, item.authorUserId, item.revision, item.updateTs), Message.MessageType.Info);
                }
            }
        }
    }
}
