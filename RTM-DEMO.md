# Unity RTM 2.3.1 Demo

This maintenance line starts from Quickstart commit
`32ac35981757799e3922a661426472bb6b9707c0`, the Example source used by SDK candidate
#687. The historical `rtm`/`dev/RtmExample` branches are separate baselines.
Use SDK `release/rtm-2.x`; keep the Example commit and SDK build in every test receipt.
This change updates the Demo, not SDK #687 or its existing test notice.

## Run the updated Demo

1. Create an empty Unity project with Unity UI support. Import
   `Agora-RTM-Plugin.unitypackage` from the verified RTM-only SDK #687 ZIP:
   https://artifactory-api.bj2.agoralab.co/artifactory/CSDC_repo/Unity_SDK_Build/ci_admin/20261111/mac/Agora_Unity_RTM_SDK_20261111_687_2.3.1.zip
2. Replace the imported file
   `Assets/Agora-RTM-Plugin/API-Example/Examples/Rtm/RtmScript/Component/RtmClientComponent.cs`
   with this branch's
   `API-Example-Unity/Assets/API-Example/Examples/Rtm/RtmScript/Component/RtmClientComponent.cs`.
   Keep the imported `.meta` file. Do not import a second copy of the Example or RTC SDK.
   A subsequent SDK build can instead select this Example branch through
   `agora_unity_quickstart_branch`, preserving its exact commit in the build receipt.
3. Open `Assets/Agora-RTM-Plugin/API-Example/RtmHomeScene.unity`.
   Enter your test project's App ID, channel and temporary RTM token. Never commit tokens
   or App Certificates. Open the Client or Presence scene.
4. Expand **RTM 2.3.1 checks** in the top right. Set `reconnectTimeout`,
   `ispPolicyEnabled`, and optional `RtmConfig.parameters` JSON **before Init**.
   SDK defaults are `0`, `false`, and empty. Use the existing user ID and Init/Login controls.
   Re-enter the scene to dispose the client and change initialization settings.
5. Enter a user ID in the checks panel and click **GetUserOnlineStatusAsync**.
   The scene log shows requested/returned user IDs, online status, errors, TokenEvent
   type/reason/time/affected message channels, and Presence `totalOccupancy`.
   Multiple queries may be in flight; each result retains its requested user ID.

## QA matrix

- On two clients, query an online user, then query after logout; exercise invalid IDs,
  failed requests and concurrent queries. An empty local ID is rejected before dispatch.
- Initialize with defaults and supported custom values. Invalid unsigned timeout input
  must produce a local error. Verify custom JSON acceptance/error through the real SDK;
  the Demo passes JSON through rather than inventing a new Native parameter schema.
- Exercise temporary-token expiry and read-permission revocation using approved test
  credentials. Check real TokenEvent fields and affected channels. The Demo does not
  fabricate events or consider offline test events service acceptance evidence.
- Subscribe to Presence, change channel membership and observe `totalOccupancy`.
- Regress login/logout, publish/subscribe, messages, stream topics, Storage, Lock,
  reconnection and scene exit/re-entry on Android/iOS/Windows/macOS.

For standalone builds add all six imported scenes, with `RtmHomeScene` first, to Build
Settings. Choose the target platform and use Unity Build/Build And Run. Existing
`Window/Agora Tools/RtmBuild` Android/iPhone commands export native projects, not a
signed APK/IPA; final platform toolchains and signing are still required.

## Repeatable offline check

With Python 3 and .NET 8 on PATH:

```sh
python3 ci/check_rtm_demo.py /absolute/path/to/Agora_Unity_RTM_SDK_20261111_687_2.3.1.zip
```

This compiles the actual modified component with actual SDK source from the candidate
ZIP. Unity presentation types are stubbed; SDK calls are mocked only for deterministic
online/offline, failure, null, exception, concurrency and stale-scene checks. It also
checks TokenEvent resources, Presence occupancy and invalid timeout rejection.
It does not prove Unity import, scene rendering, native SDK compatibility, device
login/messages/reconnect, signing or QA pass. No Unity Editor was available for the
initial verification; no runnable platform App was produced.
