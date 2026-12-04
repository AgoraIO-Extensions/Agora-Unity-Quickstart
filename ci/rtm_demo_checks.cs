// Only Unity presentation types are stubbed. All RTM interfaces/results are real candidate source.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Agora.Rtm;
using io.agora.rtm.demo;

namespace UnityEngine {
    public class MonoBehaviour { }
    public struct Vector2 { }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public struct Color { public static Color red, green; }
    public static class Screen { public static int width = 800, height = 600; }
    public static class Mathf { public static float Min(float a, float b) { return Math.Min(a, b); } }
    public class Skin { public object box; }
    public static class GUI { public static bool enabled = true; public static Skin skin = new Skin(); }
    public static class GUILayout {
        public static void BeginArea(Rect r, object style) { }
        public static void EndArea() { }
        public static bool Toggle(bool v, string label) { return v; }
        public static void Label(string text) { }
        public static string TextField(string v) { return v; }
        public static string TextArea(string v) { return v; }
        public static bool Button(string label) { return false; }
        public static Vector2 BeginScrollView(Vector2 v) { return v; }
        public static void EndScrollView() { }
    }
}
namespace UnityEngine.UI {
    public class Text { public string text; public UnityEngine.Color color; }
    public class InputField { public string text; }
    public class Toggle { public bool isOn; }
}
namespace io.agora.rtm.demo {
    public class Message { public enum MessageType { Info, Error } }
    public class IRtmComponet : UnityEngine.MonoBehaviour { public IRtmScene RtmScene; }
    public class Info { public string appID; }
    public class IRtmScene {
        public IRtmClient RtmClient;
        public Info InfoInput = new Info();
        public List<string> Log = new List<string>();
        public void AddMessage(string text, Message.MessageType type) { Log.Add(type + ":" + text); }
    }
}
public class Fake : DispatchProxy {
    public Func<MethodInfo, object[], object> Handler;
    protected override object Invoke(MethodInfo method, object[] args) { return Handler(method, args); }
    public static T Make<T>(Func<MethodInfo, object[], object> handler) {
        T proxy = Create<T, Fake>(); ((Fake)(object)proxy).Handler = handler; return proxy;
    }
}
public static class Checks {
    static void Assert(bool ok, string message) { if (!ok) throw new Exception(message); }
    static void Set(object o, string n, object v) { o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, v); }
    static int Pending(RtmClientComponent c) { return (int)c.GetType().GetField("_pendingQueries", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(c); }
    public static void Main() {
        var requests = new Dictionary<string, TaskCompletionSource<RtmResult<GetUserOnlineStatusResult>>>();
        var presence = Fake.Make<IRtmPresence>((m, args) => {
            Assert(m.Name == "GetUserOnlineStatusAsync", "Unexpected API");
            var task = new TaskCompletionSource<RtmResult<GetUserOnlineStatusResult>>();
            requests.Add((string)args[0], task); return task.Task;
        });
        var client = Fake.Make<IRtmClient>((m, args) => presence);
        var scene = new IRtmScene { RtmClient = client };
        var c = new RtmClientComponent { RtmScene = scene };
        c.QueryOnlineStatus(); Assert(requests.Count == 0, "Empty ID dispatched");
        foreach (string id in new[] { "alice", "bob", "failure", "missing", "exception", "stale" }) {
            Set(c, "_queryUserId", id); c.QueryOnlineStatus();
        }
        Assert(Pending(c) == 6, "Concurrent requests not counted");
        // Complete out of order, preserving the identity and online/offline state of each request.
        requests["bob"].SetResult(Result(false, new UserOnlineStatus { userId = "bob", online = false }));
        requests["alice"].SetResult(Result(false, new UserOnlineStatus { userId = "alice", online = true }));
        requests["failure"].SetResult(Result(true, null));
        requests["missing"].SetResult(Result(false, null));
        requests["exception"].SetException(new InvalidOperationException());
        scene.RtmClient = null;
        int logs = scene.Log.Count;
        requests["stale"].SetResult(Result(false, new UserOnlineStatus()));
        Assert(scene.Log.Count == logs, "Stale request updated scene");
        Assert(Pending(c) == 0, "Pending count leaked");
        Assert(scene.Log.Exists(x => x.Contains("requested:alice userId:alice online:True")), "Online result lost");
        Assert(scene.Log.Exists(x => x.Contains("requested:bob userId:bob online:False")), "Offline result lost");
        Assert(scene.Log.Exists(x => x.Contains("userId:failure error:-7")), "Failure lost");
        Assert(scene.Log.Exists(x => x.Contains("userId:missing missing response")), "Null result not handled");
        Assert(scene.Log.Exists(x => x.Contains("userId:exception failed:InvalidOperationException")), "Exception not handled");
        c.OnTokenEvent(new TokenEvent { affectedResources = null });
        c.OnTokenEvent(new TokenEvent { eventType = RTM_TOKEN_EVENT_TYPE.READ_PERMISSION_REVOKED,
            reason = "revoked", affectedResources = new AffectedResources { messageChannels = new ChannelList { channels = new[] { "a", "b" }, count = 2 } } });
        Assert(scene.Log.Exists(x => x.Contains("READ_PERMISSION_REVOKED") && x.Contains("channels:a,b")), "Token resources lost");
        c.OnPresenceEvent(new PresenceEvent { totalOccupancy = 17 });
        Assert(scene.Log.Exists(x => x.Contains("totalOccupancy:17")), "Presence occupancy lost");
        c.AppIdInput = new UnityEngine.UI.InputField { text = "test" };
        c.UsernameInput = new UnityEngine.UI.InputField { text = "test" };
        c.presenceTimeoutInput = new UnityEngine.UI.InputField { text = "invalid" };
        c.OnInit(); Assert(scene.Log[scene.Log.Count - 1].Contains("unsigned integer"), "Invalid timeout reached native init");
        Console.WriteLine("PASS: real SDK + Demo compile; concurrent online/offline/error/null/exception/stale results, TokenEvent resources, Presence occupancy, invalid config.");
    }
    static RtmResult<GetUserOnlineStatusResult> Result(bool error, UserOnlineStatus status) {
        return new RtmResult<GetUserOnlineStatusResult> { Status = new RtmStatus { Error = error, ErrorCode = error ? -7 : 0 },
            Response = status == null ? null : new GetUserOnlineStatusResult { Status = status } };
    }
}
