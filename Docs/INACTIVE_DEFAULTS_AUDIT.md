# Inactive defaults audit

Static audit of Game, MainMenu, Boot and 82 Cat Express prefabs on `feat/tutorial-level1`. Verified against saved YAML, prefab source GUIDs and scripts in the working tree. Runtime, Editor layout and test outcomes are unverified. Unity was not opened.

**55 A**, **22 B**, **13 C** across 90 table rows. The counts include existing inactive defaults and rows at both a source prefab and its scene use. Children whose visibility follows a parent are covered by that parent. Braces indicate siblings with the same behavior.

Scene and prefab paths below are relative to `Assets/CatExpress`. Inline `file:line` citations refer to the named source file in the audited Cat Express directories. Scene rows record scene-specific overrides or wiring. Other inherited candidates are covered in their prefab tables.

Active infrastructure stays outside the candidate list. This includes GameController and GameHud event wiring (GameController.cs:81-100, GameHud.cs:65-94), TutorialDirector subscriptions (TutorialDirector.cs:56-91), the feedback controllers (FeedbackDirector.cs:45-75), cameras, lights, and the persistent TransitionScreen root. The latter is located with an active-only find and owns AppFlow coroutines (TransitionScreen.cs:23-43, AppFlow.cs:144-185). MochiStage’s camera GameObject stays active, with its Camera component already saved disabled (MochiStage.prefab:114,137).

## Scenes/Game.unity

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `--USER INTERFACE--/GameHud/Canvas_Popups/{Result,Popups/Dim}` | Outcome, exit confirmation, or settings dim. | Inherited. No activation override on the GameHud instance (Game.unity:342). | GameHud.cs:166,184 and PopupManager.cs:112. | Make the default on GameHud.prefab. The result and dim have distinct owners. See their rows below. | **A. set inactive, no code change** |
| `--USER INTERFACE--/TutorialOverlay` | Level 1 tutorial views. | Root inherits active from TutorialOverlay.prefab:21. Its children suppress their own visuals (Game.unity:1031). | TutorialDirector.cs:203-225 calls the children. No call activates their parent. | If applying an inactive root, activate the overlay in TutorialDirector.ApplyStep before any Show or placement work. Keep the director outside. Start can bind by serialized reference. Direct-view tests must activate their fixture overlay. | **B. set inactive + code change** |
| `--WORLD--/MochiStage` | Mochi shown in a tutorial avatar. | Inherits active root (Game.unity:958, MochiStage.prefab:5138) and disables Camera and Animator components in Awake (MochiStage.cs:30-43). | MochiAvatarView.cs:34-39 calls MochiStage.Show, which only enables components at MochiStage.cs:55,75. | If changing the root, activate it at the start of MochiStage.Show so Awake initializes before animator work. Bind is reference-only (MochiAvatarView.cs:24-29). See the prefab row. | **B. set inactive + code change** |
| `CheatPanel/Window` | Debug panel opened via API, title gesture or keyboard/touch shortcut. | Inherits m_IsActive: 0 (Game.unity:500, CheatPanel.prefab:4210). | CheatTapTrigger.cs:37-44 finds the active controller and calls Open. CheatPanel.cs:67-71,131,144 switches the Window. | Keep the parent discoverable, since the title gesture uses active-only lookup and the root wires handlers and builds rows (CheatPanel.cs:82-120). | **A. set inactive, no code change** |

## Scenes/MainMenu.unity

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `--USER INTERFACE--/Canvas_MainMenu/SafeArea/TabGroup/ShopTab` | Shop selected or coin-pill shortcut. | Scene active override is 0 (MainMenu.unity:1919-1922), masking an active prefab default (ShopTab.prefab:2295). | HomeController.cs:64-69,82-86 and TabView.cs:17-29. | Shop setup binds via serialized refs at HomeController.cs:29-35,72-77 and ShopTabView.cs:31-73. No prior Awake needed by these calls. | **A. set inactive, no code change** |
| `--USER INTERFACE--/Canvas_MainMenu/SafeArea/TabGroup/GalleryTab` | Gallery selected. | Inherits ComingSoonTab.prefab:20 = 0 (MainMenu.unity:1342). | HomeController.cs:64-69 and TabView.cs:17-29. | TabView resolves its CanvasGroup on demand. HomeController can use the serialized TabView while inactive. | **A. set inactive, no code change** |
| `--USER INTERFACE--/Canvas_MainMenu/SafeArea/TabGroup/HomeTab` | Home selected, including initial menu. | Inherits HomeTab.prefab:21 = 1 (MainMenu.unity:1053). Hidden on tab switch. | HomeController.cs:33,64-69 and TabView.cs:17-29. | Starts on Home (NavBar.prefab:96, NavBarModel.cs:3). HomeController subscribes to HomeTabView events by serialized references at HomeController.cs:45-59. A default change would delay HomeTabView.Awake until Start selects Home (HomeTabView.cs:17-23). | **C. keep active** |
| `--ACTORS--/HomeTrain` | Home tab selected. | Active inherited (MainMenu.unity:819, HomeTrain.prefab:94), then SetActive on tab switch. | HomeController.cs:34,68. | HomeController is external and references the stage directly. Start/Update on the pass are deferred until activation (HomeTrainPass.cs:42-60). The lookup at AppFlowPlayModeTests.cs:290 happens after entering MainMenu, which selects Home in Start. | **A. set inactive, no code change** |
| `--USER INTERFACE--/Canvas_Popups/Dim` | At least one popup is open. | Saved inactive (MainMenu.unity:1209). PopupManager switches active state and image alpha. | MainMenu.unity:1043-1051 assigns the dim and fallback popups. PopupManager.cs:105-115 activates before the tween. | Keep its popup host active so children can wake and fit. Serialized dim reference works while inactive. | **A. set inactive, no code change** |

## Scenes/Boot.unity

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `--USER INTERFACE--/SplashScreen` | Entire Boot scene until it is replaced. | Inherits active startup art from SplashScreen.prefab:520 (Boot.unity:251). Scene switch removes it. | Authored active. Bootstrap.cs:16-25 starts Boot loading. AppFlow.cs:154-160,189-203 holds the art until destination activation. | No Show call exists in the Boot route. An inactive default would leave Boot without its art because the persistent cover is clear. | **C. keep active** |

## Prefabs/UI/GameHud.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `GameHud/Canvas_Hud/SafeArea/Boosters/Crane` | Gameplay outside tutorial suppression. | Active nested KitButton instance at GameHud.prefab:1651. Tutorial hides it using SetActive. | GameHud.cs:151-154. TutorialDirector.cs:204,338 hides and restores only when a tutorial flow exists. | Add initialization in GameController.LoadLevel after level HUD setup and before the LevelLoaded event (GameController.cs:153-160) so ordinary/direct Game starts visible. Keep GameHud active to wire the serialized Button (GameHud.cs:65-71). | **B. set inactive + code change** |
| `GameHud/Canvas_Hud/SafeArea/Boosters/ExtraLoop` | Gameplay outside tutorial suppression. | Active nested KitButton instance at GameHud.prefab:2194. Tutorial hides it using SetActive. | GameHud.cs:151-154 and TutorialDirector.cs:204,338. | Same load-time activation as Crane. RefreshHud updates counts, not active state (GameController.cs:502-510). Active-only Play Mode lookups are listed below. | **B. set inactive + code change** |
| `GameHud/Canvas_Hud/SafeArea/Feedback` | Non-empty transient status text after hints, boosters or board events. | Saved active with empty text (GameHud.prefab:937,985). Cleared to empty on reset or timer expiry. | GameHud.cs:140,157; GameController.cs:421-425,514-517. | Have GameHud.SetFeedback set the label GameObject active for a non-empty message and inactive when cleared. TMP is a serialized reference (GameHud.prefab:246). | **B. set inactive + code change** |
| `GameHud/Canvas_Popups/Result` | Win, fail, or exit confirmation. | Saved inactive (GameHud.prefab:121). SetActive hides on reset and cancel. | GameHud.cs:159-184. GameController.cs:218-234,429-433 decides when to show. | Dim, SafeArea, Panel, Action, title and body inherit Result. Safe-area layout applies on enable (SafeAreaColumn.cs:13-25). GameHud binds button references while Result is inactive (GameHud.cs:65-78). | **A. set inactive, no code change** |
| `GameHud/Canvas_Popups/Result/SafeArea/Panel/Actions/ResultHome` | Stay option for an interacted app-session exit confirmation. | Active override is 0 at GameHud.prefab:1896-1897. Level load gates it by session. Normal result switches it off. | GameController.cs:156 and GameHud.cs:116-117,164-166,181-184. | GameHud.Awake explicitly includes inactive children when finding this button label (GameHud.cs:58-62). The confirmation path activates Result, with the button eligibility primed by level load. | **A. set inactive, no code change** |
| `GameHud/Canvas_Popups/Popups/Dim` | Settings popup open. | Saved active with transparent Image (GameHud.prefab:355,396). PopupManager.Awake disables it. | PopupManager.cs:32-38,105-115 via GameHud.cs:126-136. | Serialized reference. Activation precedes fade. Keep the Popups host/manager active for dialog setup and Escape handling (GameHud.prefab:187-197, PopupManager.cs:32-48,118-130). | **A. set inactive, no code change** |

## Prefabs/UI/Tutorial/TutorialOverlay.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `TutorialOverlay` | Any tutorial child needs rendering or input. | Saved active (TutorialOverlay.prefab:21). Children hide themselves. | TutorialDirector.cs:203-225 drives children. No current root activation. | Same parent activation as Game.unity. Awake on the views is deferred if both the overlay and their own GameObjects start inactive. Set the parent active before child Show. Direct-view fixtures bypass the director. | **B. set inactive + code change** |
| `TutorialOverlay/Dim` | Tutorial spotlight/continue overlay on applicable steps. | Saved GO active, Image disabled (TutorialOverlay.prefab:176,211). Awake creates its material. Hide toggles Image.enabled after fade. | TutorialDimView.cs:36-60,85-90,137-146 and TutorialDirector.cs:235,250. | Show activates first, so Awake initializes the material before SetHoles reads it. SetPassThrough is plain field assignment (TutorialDimView.cs:94). Director subscribes by reference (TutorialDirector.cs:64). | **A. set inactive, no code change** |
| `TutorialOverlay/Hand` | Points at the target train. | Saved inactive (TutorialOverlay.prefab:123). Hide after first show switches the Visual child off. | TutorialDirector.cs:313-327; PointerHandView.cs:21-39,51-56. | Show wakes the root before Move reads its cached RectTransform. The active overlay ancestor is required for that wake. | **A. set inactive, no code change** |
| `TutorialOverlay/Hand/Visual` | Hand sprite and bob while pointing. | Saved active under the inactive Hand (TutorialOverlay.prefab:266). Awake and Hide switch it off. | PointerHandView.cs:28,38,56. | Show enables before creating the bob tween. The serialized RectTransform is usable before the child is active (PointerHandView.cs:26-28). | **A. set inactive, no code change** |
| `TutorialOverlay/MochiBubble` | Tutorial dialogue or Good Job. | Inherits active source (TutorialOverlay.prefab:324, MochiBubble.prefab:96). Uses CanvasGroup fade and raycast flags. | MochiBubbleView.cs:120-142,160-174; TutorialDirector.cs:222-223,255-259. | Apply the source prefab verdict. Serialized Bind and event hookup work before Awake. The director should wake it before first placement, and the standalone avatar API also needs a wake path. | **B. set inactive + code change** |

## Prefabs/UI/MochiBubble.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `MochiBubble` | Dialogue and Good Job UI, including Avatar and Panel artwork. | Saved active with CanvasGroup alpha 1 (MochiBubble.prefab:96,127). Awake and Dismiss use alpha and raycasts. | MochiBubbleView.cs:37-49,120-157. TutorialDirector.cs:63,75,222-223,255-259 links it. | Bind only assigns the serialized stage (MochiBubbleView.cs:35, MochiAvatarView.cs:24-29). For an inactive root, wake at the start of PlaceAtScreenFraction before the first canvas pass, and in MochiAvatarView.Show for standalone consumers that bypass Present (MochiAvatarView.cs:34-39, MochiStagePlayModeTests.cs:42-50,66-68). Present already activates before using the avatar. | **B. set inactive + code change** |
| `MochiBubble/Hint` | Delayed continue hint during Loop Limit. | Saved active (MochiBubble.prefab:316,364). Awake and ClearHint deactivate, with text alpha during fades. | TutorialDirector.cs:128-130; MochiBubbleView.cs:67-88,166-175. | Serialized TMP and anchors exist before activation. Enable before starting the hint fade, as current code does. | **A. set inactive, no code change** |
| `MochiBubble/Avatar/Fill/Cat` | Render texture assigned while the stage is shown. | Saved GO active, RawImage disabled (MochiBubble.prefab:527,562). ClearImage disables it. | MochiAvatarView.cs:34-39,50-56 toggles the component. | If changing the GO, activate image.gameObject in MochiAvatarView.Show before assigning/rendering the texture and retain clearing on hide. The avatar script is on the bubble root (MochiBubble.prefab:137-144). | **B. set inactive + code change** |

## Prefabs/UI/MochiStage.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `MochiStage` | Shared stage when an avatar requests it. | Saved active (MochiStage.prefab:5138). Camera and Animator are disabled by Awake and Hide. | MochiStage.cs:30-46,52-93. | Have Show activate its own root first. Awake sets camera/Animator flags and unscaled time before Play. Keep texture ownership and Hide cleanup valid across lifecycle callbacks. Binding alone can occur while dormant (MochiAvatarView.cs:24-29). | **B. set inactive + code change** |
| `MochiStage/Mochi` | Model meshes for the shown avatar. | Imported model instance at MochiStage.prefab:5173. Rendering is gated by Camera and animation by Animator (MochiStage.cs:35,39,75). | MochiStage.cs:52-75 does not activate the model GO. | If switched independently, Show must activate the model before enabling Animator or calling rig.ResetBurst and Play, so rig.Awake caches its scale and material block (MochiRig.cs:44-52). Imported source activeSelf is unverified in Editor. | **B. set inactive + code change** |
| `MochiStage/Mochi/…/Paper popper &#124; held in right paw` | During the Win action when its Params scale is positive. | Bound transform at MochiStage.prefab:5539. MochiRig scales to zero at rest. | MochiRig.cs:71-72 changes scale only. | If changing the GO, SetActive from the positive-pop threshold in LateUpdate before applying scale. Keep the muzzle branch active through any running confetti. Awake must still cache authored scale from the serialized Transform. Runtime effect path stays controlled by the rig. | **B. set inactive + code change** |
| `MochiStage/Mochi/…/Popper muzzle/Confetti` | Win burst trigger only. | Saved active with playOnAwake off (MochiStage.prefab:242,275,5540). Emits on Play. | MochiRig.cs:74-87 calls Play and Stop/Clear. | SetActive(true) before Play in the burst branch if starting inactive. Any deactivation has to preserve the live burst until it finishes, or happen on ResetBurst. Tests obtain the ParticleSystem with includeInactive (MochiStagePlayModeTests.cs:109). | **B. set inactive + code change** |

## Prefabs/UI/Debug/CheatPanel.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `CheatPanel/Window` | F1, touch shortcut or title gesture opens it. | Saved inactive (CheatPanel.prefab:4210), and Awake calls SetOpen(false). | CheatPanel.cs:67-71,106-107,131,142-145. | Do not change the controller root. Its Awake and Start bind and populate children, and CheatTapTrigger.cs:37 finds it by type before opening. | **A. set inactive, no code change** |
| `CheatPanel/Window/Body` | Expanded debug window. | Saved active beneath Window (CheatPanel.prefab:2892-2895,313). ToggleCollapse independently toggles it. | CheatPanel.cs:142-151. | The first opening expects expanded controls. Starting Body inactive would make the first window collapsed while the header is authored expanded (CheatPanelBuilder.cs:66,146-147). | **C. keep active** |
| `CheatPanel/Window/Body/Levels/Viewport/Content/LevelTemplate` | Never shown itself. Clones are visible for matching level rows. | Saved inactive (CheatPanel.prefab:2753,329). | CheatPanel.cs:110-120,184-186 activates clones and filters them. | Template stays inactive. The clone label search uses GetComponentInChildren without includeInactive before clone activation (CheatPanel.cs:117-119). This pre-existing ordering is a static risk for the inactive Label and warrants verification. | **A. set inactive, no code change** |
| `CheatPanel/Window/Body/ResultText` | Response to jump/restart/filter actions that call Say. | Saved active with empty text (CheatPanel.prefab:2597,2645). | CheatPanel.cs:189 assigns text only. | Have Say activate ResultText for a non-empty response. It uses a serialized label (CheatPanel.prefab:318). | **B. set inactive + code change** |

## Prefabs/UI/FeedbackBubble.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `FeedbackBubble` | A transient train or station response. | Prefab root active (FeedbackBubble.prefab:203). Runtime instances are absent until created, then returned inactive to pool. | FeedbackDirector.cs:134-141,156-157 requests it. TrainBubbles.cs:76-103 activates before text, placement and sequence. TrainBubbles.cs:144-154 deactivates. | The parent Canvas_Banners/SafeArea is an active mount (Game.unity:1256, Canvas_Banners.prefab:19,69). Keep the TrainBubbles controller subscribed and its LateUpdate running (TrainBubbles.cs:34-58). | **A. set inactive, no code change** |

## Prefabs/Game/Feedback.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `Feedback/Visuals/Steam/SteamPuff` | Moving or departing engines puff. | Nested source active (Feedback.prefab:1891, SteamPuff.prefab:20). Zero continuous emission (SteamPuff.prefab:870-874). | FeedbackDirector.cs:89-90,125-126. SteamEmitter.cs:97-107 emits directly. | If starting the particle GO inactive, activate it immediately before Emit in SteamEmitter.Puff. Keep SteamEmitter and its scheduling active. Deactivating before particle lifetime ends would erase the visible effect. | **B. set inactive + code change** |
| `Feedback/Visuals/Sparkles/Sparkle` | Passenger landing or station completion. | Nested source active (Feedback.prefab:1958, Sparkle.prefab:20). Zero continuous emission (Sparkle.prefab:870-874). | FeedbackDirector.cs:150-154 and SparkleEmitter.cs:21-26. | If starting the particle GO inactive, activate it before Emit in SparkleEmitter.Emit after the count guard. Keep the emitter separate from that child. | **B. set inactive + code change** |

## Prefabs/Game/FX/SteamPuff.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `SteamPuff` | Manual train steam particles. | Saved active, playOnAwake enabled, zero continuous emission (SteamPuff.prefab:20,53,870-874). | SteamEmitter.cs:97-107 emits directly. | An inactive source carries to its Feedback instance. Use the activation at SteamEmitter.Puff described in Feedback.prefab's table. | **B. set inactive + code change** |

## Prefabs/Game/FX/Sparkle.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `Sparkle` | Manual landing/completion sparkles. | Saved active, playOnAwake enabled, zero continuous emission (Sparkle.prefab:20,53,870-874). | SparkleEmitter.cs:21-26 emits directly. | An inactive source carries to its Feedback instance. Use the activation at SparkleEmitter.Emit described in Feedback.prefab's table. | **B. set inactive + code change** |

## Prefabs/Game/LoopGlowStrip.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `LoopGlowStrip` | Nonempty loop or warning flash. | Saved active (LoopGlowStrip.prefab:21). Runtime strip constructed by BoardView.cs:611-623. Its visibility is material-property alpha. | FeedbackDirector.cs:91 and LoopGlow.cs:36-46,50-73. | If starting inactive, let LoopGlow.Apply switch the strip on when computed alpha is positive, before it returns for a colour cache hit. Clear/new attempt must leave zero alpha and keep the cache consistent. The BoardView holds the renderer reference independently of active state (BoardView.cs:139-140). | **B. set inactive + code change** |

## Prefabs/Game/TrainCar.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `TrainCar` | Yard or loop movement, or a Home consist car. | Root saved active (TrainCar.prefab:51). BoardView deactivates hidden cars and also uses render opacity at tunnel mouths. | BoardView.cs:369-395. HomeTrainPass.cs:58-117 updates the consist but only HomeController.cs:68 toggles its parent. | Default shared root stays active because the menu never activates the individual cars. AppFlowPlayModeTests.cs:293-296 uses active-only car enumeration. | **C. keep active** |
| `TrainCar/Visual/CarriageModel` | Carriage variant selected. | Saved active (TrainCar.prefab:18); game Draw switches on whether the car is an engine. | TrainCarView.cs:164-165. HomeTrain overrides this branch off on its Engine only (HomeTrain.prefab:642). | Keep the authored carriage default for Home carriage instances. HomeTrainPass selects paint, and does not call Draw (HomeTrainPass.cs:109-117). Changing this default would require a Home-side activation or explicit active overrides on the two carriage instances. | **C. keep active** |
| `TrainCar/Visual/EngineModel` | Engine variant selected. | Saved inactive (TrainCar.prefab:233). Home engine instance overrides it on (HomeTrain.prefab:702). | BoardView.cs:393-394 to TrainCarView.cs:164. Home uses its saved override. | TrainCarView.Awake uses includeInactive to cache child renderers (TrainCarView.cs:64). Keep the Home engine override. | **A. set inactive, no code change** |
| `TrainCar/Visual/Hint` | Stored-solution hint marks an engine. | Saved inactive (TrainCar.prefab:118). | GameController.cs:348-359 requests the hint. BoardView.cs:393-394 forwards hinted; TrainCarView.cs:166 toggles it. | Serialized highlight reference. The first Draw can activate it as needed. The Hint HUD button is a separate, always-present control (GameHud.prefab:2053, GameHud.cs:65-71). | **A. set inactive, no code change** |
| `TrainCar/Visual/{CarriageModel/CarriageVariant0,EngineModel/EngineVariant1}/Visual/RoofEmblem` | Painted emblems on stocked cars and engines. The carriage emblem disappears when empty. | TrainCar.prefab:89-91 references both renderers. The GameObject is active where its model branch is active (Prefabs/Game/Models/CarriageVariant0.prefab:169, Prefabs/Game/Models/EngineVariant1.prefab:219). | TrainCarView.cs:127-151 updates material and Renderer.enabled. | If changing the emblem GameObjects themselves, activate them in TrainCarView.ApplyPaint with the existing occupancy condition. Preserve menu SetCoat, which calls ApplyPaint before the pass (HomeTrainPass.cs:109-117). | **B. set inactive + code change** |

## Prefabs/Game/TrainEngineLong.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `TrainEngineLong` | Long engine visible on the board. | Inherits the active TrainCar root (TrainEngineLong.prefab:34, TrainCar.prefab:51). BoardView toggles visibility near portals. | BoardView.cs:312-333,369-395. | SetCoat runs before first Draw and explicitly initializes with includeInactive, so it does not need Awake first (TrainCarView.cs:51-65,127-136). This variant is used by gameplay, with the Home engine using TrainCar directly (HomeTrain.prefab:633). | **A. set inactive, no code change** |

## Prefabs/Game/PassengerMarker.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `PassengerMarker` | Station seat placeholder/passenger or a hopping passenger instance. | Saved active (PassengerMarker.prefab:185). Runtime instances toggle according to needed seats or flyers. | StationView.cs:82-100 and BoardView.cs:443-468. | Both callers activate their required instances. The flying caller sets the pose before activating and uses serialized pose transforms, with no Awake dependency in SetPose (PassengerView.cs:45-51). | **A. set inactive, no code change** |
| `PassengerMarker/Visual/CatJump` | Flying pose. | Inactive instance override at PassengerMarker.prefab:801-802. | BoardView.cs:448-450 to PassengerView.cs:45-56. | Uses serialized pose root (PassengerMarker.prefab:221-226). Parent marker must be activated before rendering. | **A. set inactive, no code change** |
| `PassengerMarker/Visual/CatCurled` | Occupied resting seat. | Saved active inherited (PassengerMarker.prefab:827). Switching pose or an empty seat deactivates it. | PassengerView.cs:48,58 and StationView.cs:94-100. | Serialized root (PassengerMarker.prefab:215-220). Occupied seat and flying branches explicitly set its state. | **A. set inactive, no code change** |
| `PassengerMarker/Cushion` | Station resting pose or empty seat. | Saved active (PassengerMarker.prefab:674). Suppressed in-flight. | PassengerView.cs:50,57. | All pose entry points explicitly set the cushion's active state. | **A. set inactive, no code change** |
| `PassengerMarker/Cushion/{PawPad,PawToe1,PawToe2,PawToe3}` | Empty seat marks. | The GameObjects are saved active (PassengerMarker.prefab:20,103,427,510). ShowResting toggles the four Renderer.enabled flags. | PassengerView.cs:54-61, bound at PassengerMarker.prefab:229-233. | If changing these GOs, ShowResting must set each mark GameObject active when the seat is empty, as well as handle its renderer. The cushion must be active before the marks can render (PassengerView.cs:54-61). | **B. set inactive + code change** |

## Prefabs/Menu/Models/HomeTrain.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `HomeTrain` | Home tab's crossing or parked train and rail. | Saved active (HomeTrain.prefab:94). Tab switching uses SetActive. | HomeController.cs:34,68. | OnEnable starts pass scheduling and Start validates its references (HomeTrainPass.cs:42-60). The external controller can wake it. AppFlowPlayModeTests.cs:290 looks for it after menu start. | **A. set inactive, no code change** |
| `HomeTrain/Stage/Track/Rail 1–11` | As many authored rail sections as fit the current camera width. | Nested active rails begin at HomeTrain.prefab:177, with count-based SetActive once width is known. | HomeTrainPass.cs:58-65,120-132. | Transform child iteration includes inactive sections. ResizeTrack runs before the pass positioning in Update. Tests enumerate active sections after resize (AppFlowPlayModeTests.cs:298-301). | **A. set inactive, no code change** |
| `HomeTrain/Stage/Train/Engine/Visual/EngineModel` | The engine in the Home consist. | Explicit on override (HomeTrain.prefab:702) to TrainCar.prefab:233. | Authored override. HomeTrainPass.cs:109-117 selects paint; it never activates this branch. | The purpose of this instance is to present an engine on Home. Its authored on/off variant overrides remain needed. | **C. keep active** |

## Prefabs/Menu/UI/Home/ComingSoonTab.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `ComingSoonTab (GalleryTab instance)` | Gallery selected. | Saved inactive (ComingSoonTab.prefab:20). TabView.Hide also deactivates it. | HomeController.cs:32-33,64-69 and TabView.cs:17-29. | TabView resolves CanvasGroup lazily. Serialized reference is valid while hidden. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Home/HomeTab.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `HomeTab` | Initial and selected Home page. | Saved active (HomeTab.prefab:21). Hidden when leaving Home. | HomeController.cs:33,64-69 and TabView.cs:17-29. | This is the authored open tab. HomeController.cs:45-59 subscribes to the view's events, with the page's buttons wired by HomeTabView.Awake (HomeTabView.cs:17-23). Keep its startup behavior. | **C. keep active** |

## Prefabs/Menu/UI/Home/NavItem.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `NavItem/Highlight` | The currently selected tab. | Saved inactive (NavItem.prefab:20). | NavBar.cs:21-45 calls NavItem.SetSelected, which toggles it (NavItem.cs:37-40). | A serialized child reference. The surrounding nav item and NavBar remain active from Awake to wire selection. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Home/ShopTab.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `ShopTab` | Shop selected. | Saved active in the asset (ShopTab.prefab:2295), scene override inactive (MainMenu.unity:1919-1922). | HomeController.cs:30,64-69,82-86 and TabView.cs:17-29. | ShopTabView.Setup at HomeController.cs:72-77 uses serialized references without waiting for the ShopTab to wake (ShopTabView.cs:31-73). The fade starts after activation. | **A. set inactive, no code change** |
| `ShopTab/Scroll/Viewport/Content/BoosterGrid/Booster2` | Only when the third configured offer is a supported booster. | Nested instance inherits active (ShopTab.prefab:6565,2371-2374; BoosterTile.prefab:173). Current third entry is Flare (ShopConfig.asset:47, BoosterId.cs:7) and Setup hides it. | ShopTabView.cs:59-68 activates supported offers explicitly. | Serialized tile and label references support setup while the tab is asleep (BoosterPackTile.cs:15-21). Current Flare entry remains hidden. | **A. set inactive, no code change** |
| `ShopTab/Toast` | Shop action result message. | Saved active (ShopTab.prefab:5145,2376). Setup and timeout hide via SetActive. | ShopTabView.cs:31-37,108-126. | Say activates the label first. Its hide coroutine is on ShopTabView, whose tab must be active. OnDisable stops the coroutine when leaving the tab. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Popups/CoinShopPopup.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `CoinShopPopup` | If opened through the menu's registered popup fallback. | Saved active (CoinShopPopup.prefab:2686). Runtime popup manager creates on demand and hides between bind and Show. | MainMenu.unity:1046-1051 registers fallbacks. PopupManager.cs:51-73 and UiPopup.cs:78-89. No gameplay call opening this type was found in the scoped scripts. | Current Setup touches serialized parts only (CoinShopPopup.cs:29-52). UiPopup.Show activates before reading Awake-initialized group/base position. | **A. set inactive, no code change** |
| `CoinShopPopup/Toast` | A pack purchase callback supplies feedback. | Saved inactive (CoinShopPopup.prefab:1569). Setup hides it again. | CoinShopPopup.cs:29-32,48-52 explicitly activates it. | Serialized TMP reference. Parent Show still controls whether a callback's message is visible. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Popups/ComingSoonPopup.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `ComingSoonPopup` | Locked chest, privacy, full lives or refill information. | Saved active (ComingSoonPopup.prefab:155). Dynamic instance opens/closes via UiPopup. | HomeController.cs:89-119 and PopupManager.cs:51-73, UiPopup.cs:78-89,117-124. | Setup writes serialized text and button references (ComingSoonPopup.cs:15-20). Awake must run before fade/fit, and Show activates before using its cache. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Popups/ConfirmPurchasePopup.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `ConfirmPurchasePopup` | Simulated purchase confirmation. | Saved active (ConfirmPurchasePopup.prefab:475). Dynamic instance opens/closes via UiPopup. | ShopActions.cs:31, PopupManager.cs:51-73, UiPopup.cs:78-89,117-124. | Setup uses serialized fields and stores callbacks (ConfirmPurchasePopup.cs:19-26). Show wakes it before animation. Active-only tests find it after the purchase action. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Popups/LivesPopup.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `LivesPopup` | A lives refill is offered. | Saved active (LivesPopup.prefab:1938). Dynamic instance opens/closes via UiPopup. | HomeController.cs:89-111; PopupManager.cs:51-73, UiPopup.cs:78-89,117-124. | Setup binds serialized controls and Refresh writes text (LivesPopup.cs:21-27,53-59). The timer Update only needs to run while open. Active-only tests find this after opening. | **A. set inactive, no code change** |

## Prefabs/Menu/UI/Popups/SettingsPopup.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `SettingsPopup` | Settings from Home or Game gear. | Saved active (SettingsPopup.prefab:2554). Dynamic instance opens/closes via UiPopup. | HomeController.cs:116-117, GameHud.cs:126-136, PopupManager.cs:51-73, UiPopup.cs:78-89,117-124. | Setup uses serialized parts and RectTransform data (SettingsPopup.cs:25-47, ToggleRow.cs:18-32). Show wakes the root before fit and fade. The Game debug title trigger still needs an active CheatPanel controller. | **A. set inactive, no code change** |
| `SettingsPopup/Buttons/Restart` | Settings has a restart callback (Game). | Saved active (SettingsPopup.prefab:770). Setup gates via SetActive. | SettingsPopup.cs:29,31, GameHud.cs:126-136 and HomeController.cs:116. | Serialized Button is wired while inactive. Parent settings panel starts on show. | **A. set inactive, no code change** |
| `SettingsPopup/Buttons/Home` | Settings has a leave callback (Game app session). | Saved active (SettingsPopup.prefab:2012). Setup gates via SetActive. | SettingsPopup.cs:30,32 and GameController.cs:188-189. | Serialized Button is wired before activation. Direct Game and Home menu pass null for this action. | **A. set inactive, no code change** |
| `SettingsPopup/Function/Privacy` | Home settings supplies the privacy callback. | Saved active (SettingsPopup.prefab:2147). Setup gates via SetActive. | SettingsPopup.cs:28,33, HomeController.cs:116-117 and GameHud.cs:131. | Uses serialized button. Game passes null, so its branch stays off. | **A. set inactive, no code change** |

## Prefabs/UI/Flow/TransitionScreen.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `TransitionScreen/Cover` | Shows the opaque loading backdrop during covered swaps. | Saved active (TransitionScreen.prefab:1162). Parent CanvasGroup fades to clear; active state stays on. | TransitionScreen.cs:32-50,55-85. AppFlow.cs:206-217 drives cover and reveal. | This is part of the persistent cover and has no independent activation. Keeping the cover root and its Backdrop active preserves the coroutine host and first frame (TransitionScreen.cs:23-43, AppFlow.cs:144-185). | **C. keep active** |
| `TransitionScreen/LoadingJourney` | Loading landscape and animated train while covered. | Saved active (TransitionScreen.prefab:502). Hidden by the parent CanvasGroup. Begin and Stop gate graphic updates (LoadingJourneyGraphic.cs:108-146). | TransitionScreen.cs:47-71 controls the graphic. No SetActive call. | Keep active in the persistent cover. Its graphic needs to render from cover-in, and five tests get it with active-only child lookup immediately after Instantiate. | **C. keep active** |
| `TransitionScreen/SafeArea/Wordmark` | Loading title and dots while the live journey runs. | Saved active (TransitionScreen.prefab:20,68). Hidden by the parent CanvasGroup. | LoadingJourneyGraphic.cs:164-174 drives text and color. TransitionScreen.cs:47-71 controls the enclosing cover. | Keep active as part of the persistent cover. Two tests use an active-only TMP child lookup (LoadingJourneyPlayModeTests.cs:114,122). | **C. keep active** |

## Prefabs/UI/Flow/SplashScreen.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `SplashScreen` | Entire Boot scene. Backdrop, title, train and steam shapes are one authored composition. | Saved active (SplashScreen.prefab:520) and mounted directly (Boot.unity:251). | No separate activation. Bootstrap.cs:16-25 and AppFlow.cs:189-203 leave the Boot scene when ready. | The app deliberately keeps the persistent cover transparent on this route (AppFlow.cs:154-160). Its prefab is retained even though Boot is the scene name. | **C. keep active** |

## Prefabs/UI/Flow/MainMenuScreen.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `MainMenuScreen/SafeArea/ShopTab` | Shop selected in this alternate menu prefab. | Saved inactive (MainMenuScreen.prefab:5120). | MainMenuController.cs:246-253 explicitly selects the page. | Offers are bound at MainMenuController.cs:181-183,424-426 with includeInactive for label lookup. This is a separate prefab route from MainMenu.unity. | **A. set inactive, no code change** |
| `MainMenuScreen/SafeArea/GalleryTab` | Gallery selected in this alternate menu prefab. | Saved inactive (MainMenuScreen.prefab:169). | MainMenuController.cs:246-253 explicitly selects the page. | Page uses serialized references on the active controller (MainMenuController.cs:141-174). | **A. set inactive, no code change** |
| `MainMenuScreen/SafeArea/HomeTab` | Initial Home page in this alternate menu prefab. | Saved active (MainMenuScreen.prefab:3159), hidden on tab change. | MainMenuController.cs:141-166,246-253. | Serves as the initially open tab. Keep its authored initial state. | **C. keep active** |
| `MainMenuScreen/Canvas_Popups` | Alternate menu's dialog shell including Dim and shared panel. | Saved inactive (MainMenuScreen.prefab:1195). | MainMenuController.cs:373-397 opens and closes it. | Buttons are wired from serialized references at MainMenuController.cs:178-180. The shell can remain asleep until shown. | **A. set inactive, no code change** |
| `MainMenuScreen/Canvas_Popups/SafeArea/Panel/SettingsRows` | Alternate menu settings only. | Saved inactive (MainMenuScreen.prefab:3554) and suppressed for other popup types. | MainMenuController.cs:309-317,373-377. | ShowSettings opens the parent via ShowPopup before it enables this branch. | **A. set inactive, no code change** |
| `MainMenuScreen/Canvas_Popups/SafeArea/Panel/Secondary` | An alternate popup supplies a secondary action. | Nested KitButton active under the hidden shell (MainMenuScreen.prefab:8465,1428; KitButton.prefab:155). | MainMenuController.cs:373-391 calls SetActive based on the callback. | Binding and label assignment use serialized references (MainMenuController.cs:179-180,381-384). | **A. set inactive, no code change** |
| `MainMenuScreen/SafeArea/Feedback` | Alternate menu status message. | Saved active (MainMenuScreen.prefab:5854). Cleared or updated as text only. | MainMenuController.cs:212,228,369 sets text. | If changing the GO, add SetActive based on non-empty text in the status writer at MainMenuController.cs:369 and use the same path for clears at 212 and 228. References are serialized. | **B. set inactive + code change** |

## Prefabs/Menu/Models/Frozen.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `Frozen` | A shooter is frozen or shattering in the imported menu-model system. | Saved inactive (Frozen.prefab:19). Reset and shatter end deactivate it. | ShooterView.cs:304-313 forwards SetFrozen. FrozenView.cs:92-110,154-168 toggles it. | FrozenView.Cache accesses serialized transforms before activation (FrozenView.cs:37-55,94). The nested runtime path is verified in code. An in-scope scene instance of this system was not verified. | **A. set inactive, no code change** |
| `Frozen/Ice` | Visible frozen block. | Nested instance beneath inactive parent (Frozen.prefab:437,52), toggled by the view. | FrozenView.cs:63,106,144. | Cache reads its transform before first show (FrozenView.cs:37-42). Serialized reference survives inactivity. | **A. set inactive, no code change** |
| `Frozen/Puddle` | Shows as the ice melts. | Saved active under inactive root (Frozen.prefab:74). Reset and shatter hide it. | FrozenView.cs:64,108,145. | Show wakes it before SetPuddle. Cache reads authored scale from the serialized transform (FrozenView.cs:42). | **A. set inactive, no code change** |
| `Frozen/Number` | Remaining taps displayed on ice. | Saved active under inactive root (Frozen.prefab:195). Shatter hides it. | FrozenView.cs:109,146. | Show enables the serialized text before writing the count. | **A. set inactive, no code change** |
| `Frozen/Shards` | Ice shatter effect. | Saved inactive by instance override (Frozen.prefab:372-373). | FrozenView.cs:69-72,154-168 activates before shatter tweens. | Cache uses Transform.GetChild, which traverses inactive children (FrozenView.cs:43-53). Animation begins after activation. | **A. set inactive, no code change** |

## Prefabs/Menu/Models/Shooter.prefab

| Object path | Visible when | Today it is hidden by | Who activates it (file:line) | Risks | Verdict |
| --- | --- | --- | --- | --- | --- |
| `Shooter` | A visible runner in the imported HomeWalkers path. | Saved active (Shooter.prefab:3330); HomeWalkers instantiates and hides it during intervals. | HomeWalkers.cs:24-30,44-50,57-71. | StartRun wakes it before Initialize. No scene reference to HomeWalkers found in Boot, Game, or MainMenu. Other deployment of this prefab is unverified. | **A. set inactive, no code change** |
| `Shooter/Number` | Ammo/count when shown by the shooter mode. | Saved active (Shooter.prefab:1688,3460). Explicit hides for secret, frozen or runner display. | ShooterView.cs:121,273-288,304-326. HomeWalkers.cs:68 hides the runner's number. | Uses a serialized label, then checks activeSelf before toggling. | **A. set inactive, no code change** |
| `Shooter/IcePanel` | Fallback flat ice effect only when no FrozenView is supplied. | Saved inactive (Shooter.prefab:1116). The current prefab has FrozenView assigned (Shooter.prefab:3461-3462). | ShooterView.cs:304-313. Fallback activates iff frozen and no FrozenView. | Keep the authored inactive state. Current prefab uses the nested Frozen system. | **A. set inactive, no code change** |
| `Shooter/SecretMask` | Secret shooter is hidden. | Saved inactive (Shooter.prefab:3689,3479). | ShooterView.cs:114,279-289 toggles it and renderer visibility. | A serialized object survives hidden state. SetHidden also changes the number and front rim. | **A. set inactive, no code change** |
| `Shooter/Visual/character_animations/Armature_Character/mixamorig:Hips/mixamorig:Spine/outline/FrontOutline` | Tappable shooter rim. | Saved active (Shooter.prefab:3159,3480), gated by SetRim. | ShooterView.cs:226-228,288,337. | The rig reference is serialized, and the optional direct GetComponent is on the specified object (ShooterView.cs:337). Runtime callers in the three scenes are unverified. | **A. set inactive, no code change** |
| `Shooter/Visual/character_animations/Armature_Character/mixamorig:Hips/mixamorig:Spine/outline/{SandFill,character_outline}` | Visible shooter body rendering, suppressed in secret mode. | Saved active (Shooter.prefab:201,3941). SetBodyVisible uses Renderer.enabled. | ShooterView.cs:156-161,279-289. | These renderers depend on the shared animated hierarchy. Keep the GameObjects active so existing renderer gating and animation bindings work. A GO-level change would need activation in SetBodyVisible and proof skin/barrel bindings do not depend on the active path. | **C. keep active** |
| `Shooter/Zzz/Z` | Sleeping text particle template. Only clones appear. | Saved inactive template (Shooter.prefab:20,2858). | ShooterView.cs:349-353 requests it. SleepingZzz.cs:26-30 activates pooled clones. | Template stays inactive. Keep the Zzz behaviour's parent available for its effect tick (SleepingZzz.cs:33-48). | **A. set inactive, no code change** |

## Other prefabs reviewed

The files below have no additional candidate with an independent runtime visibility path. Active controllers, structural roots, ordinary model parts and content shown whenever its parent is shown are included in the review. Nested uses of a prefab already listed above are covered by its source row. Permanently dormant nodes with no show path are listed under Questions.

| Folder under Prefabs | Prefabs |
| --- | --- |
| Environment/Nature | BushA, BushB, FlowerA, GrassA, RockA, RockB, TreeA, TreeB, TreeC |
| Game | Board, BoardBlock, BoardCamera, Depot, GameController, JunctionLeft, JunctionRight, KeyLight, LoopSign, Station, TrackSegment, Tunnel, YardRailCorner, YardRailStraight |
| Game/Models | BarrierStraight, CarriageVariant0, CarriageVariant1, Cat, Depot, EngineVariant0, EngineVariant1, Handcar, RailCorner, RailStraight, RailTripleLeft, RailTripleRight, SemaphoreStraight, StationPlatform, SwitchHardware, TunnelModel |
| Menu/Models | IceCube, IceShards |
| Menu/UI/Home | BoosterTile, BundleCard, CoinPill, Gear, LivesPill, NavBar, Topbar |
| UI | Canvas_Banners, EventSystem |
| UI/Flow | BootController |
| UI/Kit | KitButton, KitButtonPrimary |
| UI/Tutorial | TutorialDirector |

## Test lookup risks

These are the affected lookups if the named target is inactive when the test reaches it. The test outcome is a static prediction. The proposed activation order preserves lookups made after Show unless a fixture bypasses the new owner.

| Test | Lookup and effect |
| --- | --- |
| `CheatAccessPlayModeTests.FifthQuickTapOnSettingsTitleOpensThePanelAndClosesSettings`, `GapBetweenTapsRestartsTheCount`, `PanelHasNoOpenButtonAndCanBeOpenedThroughItsApi` | The shared `SetUp` searches for the controller before the window opens and asserts it exists (CheatAccessPlayModeTests.cs:22-32,39,59,80). Keeping the parent active preserves all three. The settings title lookup is after opening (CheatAccessPlayModeTests.cs:90-100). |
| `HudPausePlayModeTests.PausedAttemptFreezesTimeAndInputUntilResumedAndClearsOnLoad` | Active-only named lookup of ExtraLoop before any tutorial completion (HudPausePlayModeTests.cs:40,53). Load-time activation is required if that prefab default changes. |
| `LoopSignPlayModeTests.LoopSignShowsInitialAndBoostedCapacityAndIsReplacedOnLevelLoad` | Active-only named lookup of ExtraLoop (LoopSignPlayModeTests.cs:22,36). |
| `GreyboxPlayModeTests.M3_NoRoomAndOutOfMovesReachTheFailPanelAndCanRetry`, `M3_CarriageTapBoostersRestartAndSceneReloadUseFreshState` | Active-only named button helper (GreyboxPlayModeTests.cs:259) used for boosters during ordinary Game startup (GreyboxPlayModeTests.cs:160,169-170,199,211). |
| `AppFlowPlayModeTests.RetryAfterARealLossRebuildsTheSameSavedLevel` | Active-only booster button finds after Game is entered (AppFlowPlayModeTests.cs:121,134-135,432-433). In `ShopConfirmationsAndSettingsPersistAndPurchasedBoostersReachGame`, the popup type finds are after selection/opening (AppFlowPlayModeTests.cs:160,173-202,437), so inactive popup prefab roots preserve those lookups if Show remains synchronous. |
| `FeedbackPlayModeTests.Ki10_TwoDeparturesInTheSameWindowGiveBothTrainsAFullBurst`, `Ki10_SteamStopsWhenTheLevelEnds` | Active-only SteamEmitter lookup before emission (FeedbackPlayModeTests.cs:110,115,169,175). Keep the emitter GO active. Its ParticleSystem is obtained through a field (FeedbackPlayModeTests.cs:106-107). The second case also finds ExtraLoop and Crane before they are used (FeedbackPlayModeTests.cs:179-181). |
| `AppFlowPlayModeTests.HomeTrainCrossesItsTrackAndParksWithReducedMotion` | Active-only HomeTrainPass lookup and TrainCarView enumeration (AppFlowPlayModeTests.cs:283,290-296,437). HomeController selects/activates the parent in Start, and the nested cars must remain active. |
| `LoadingJourneyPlayModeTests.DawnAndDuskPlayOnlyWhileTheCoverIsVisible`, `ReducedMotionShowsAParkedTrainAndDestinationSky`, `RevealWaitsForTheTrainToFinishItsPass`, `ReducedMotionRevealDoesNotWaitForATrain`, `LoadingLabelAnimatesItsDots` | Active-only child finds for LoadingJourneyGraphic immediately after instantiation (LoadingJourneyPlayModeTests.cs:32,63,82,109,121). The last two also find the label with default lookup (LoadingJourneyPlayModeTests.cs:114,122). |
| `BootFlowPlayModeTests.BootHoldsTheArtWithTheCoverClearBeforeOpeningHome` and `AppFlowPlayModeTests.FreshBootContinuesInGameAndHomeResumesTheSavedLevel` | Active-only Bootstrap and TransitionScreen finds, including observation before Boot clears (BootFlowPlayModeTests.cs:22,41,57-65,71 and AppFlowPlayModeTests.cs:43,51-52). The persistent root is excluded from inactivity. |
| `TutorialPlayModeTests.FirstLevelTeachesBothTrainsAndSavesAfterTheProudBubble` | Active-only find of MochiStage while Good Job is visible (TutorialPlayModeTests.cs:25,100-103,247-251). Otherwise this test uses serialized parts for the views and boosters (TutorialPlayModeTests.cs:32-37,211-215). Stage activation must happen in Show before this lookup. |
| `TutorialViewsPlayModeTests.DimBlocksOutsideItsHoleAndReleasesInputAfterHiding`, `HandKeepsItsBobWhenMovedAndStopsOnHideOrReducedMotion`, `BubbleReceivesClicksShowsItsHintAndReleasesInputOnHide` | The fixture uses includeInactive (TutorialViewsPlayModeTests.cs:37-46,187-191) so type lookup itself survives. It calls child Show directly (TutorialViewsPlayModeTests.cs:76,108,149-150). If the overlay root starts inactive, the tests must activate it before calling the child views. |
| `MochiStagePlayModeTests` fixture | The stage's Camera, Animator, rig, avatar image and confetti are searched with includeInactive (MochiStagePlayModeTests.cs:47-50,109). No lookup change expected with the proposed Show activation. The tests still require the enabled state reported by Show/Hide (MochiStagePlayModeTests.cs:66-76,139-150). |

## Questions and unverified items

- Can the first inactive Mochi bubble's safe-area position be confirmed at the smallest viewport? The director places it before Show, and the current code calls ForceUpdateCanvases on that path (TutorialDirector.cs:255-259, MochiBubbleView.cs:97-115). This has only been checked in source.
- Should permanently dormant imported visuals be treated as an authoring-only cleanup? The two inactive station platform targets are file IDs `4385218845807466264` and `6671970241948047468` (Station.prefab:167-169,211-213). Their imported node names and any animation-driven activation are unverified. Other dormant branches include the duplicate Shooter outline skeleton and mesh (Shooter.prefab:2468,4582), the old loading TrainMark (TransitionScreen.prefab:227, with the live graphic driven at TransitionScreen.cs:55-71), and the hidden coin decoration in the demo refill button (LivesPopup.prefab:1570, LivesPopup.cs:21-27).
- Should the retired Flare decorations be hidden in prefab authoring as well? The bundle and mega pack bindings always disable the third badge (BundleCard.prefab:18, BundleCard.cs:23-26, ShopTab.prefab:4999, MegaPackCard.cs:18-21). No reveal path was found for those badges. They are outside the transient runtime verdicts.
- Are CoinShopPopup, the alternate MainMenuScreen, and the imported shooter/frozen effects still intended entry points? The current MainMenu registers CoinShopPopup (MainMenu.unity:1046-1051) and opens the Shop tab from its coin pill (HomeController.cs:82-86). The alternate menu has its own show code (MainMenuController.cs:246-253,373-397). The shooter has a coded HomeWalkers consumer (HomeWalkers.cs:24-30,57-71), but a live consumer in the three scoped scenes was unverified.
- Does the cheat list's existing inactive-clone label lookup work on first open in the current Editor version? The clone is read before SetActive, and both the template and window are saved inactive (CheatPanel.cs:110-120, CheatPanel.prefab:2753,4210). This audit did not run Unity.
