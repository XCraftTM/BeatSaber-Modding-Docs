using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ApiExtractor;

internal sealed record TargetSpec(
    string CategoryDir,
    string CategoryTitle,
    string TypeName,
    string? PreferredAssembly = null,
    string? ModdingNote = null,
    string? QuestEquivalent = null);

internal sealed record XmlMemberDoc(string? Summary, string? Remarks, string? Returns, Dictionary<string, string> Params);

internal sealed record ExtractedField(string Name, string Type, string Access, bool IsStatic, bool IsReadOnly, string? ConstantValue);
internal sealed record ExtractedProperty(string Name, string Type, bool HasGetter, bool HasSetter, bool IsStatic, string? Doc);
internal sealed record ExtractedEvent(string Name, string Type, bool IsStatic, string? Doc);
internal sealed record ExtractedParam(string Name, string Type, bool IsOut, bool IsRef, bool IsOptional);
internal sealed record ExtractedMethod(
    string Name,
    string ReturnType,
    List<ExtractedParam> Params,
    string Access,
    bool IsStatic,
    bool IsVirtual,
    bool IsAbstract,
    string? Doc,
    string? ReturnsDoc,
    Dictionary<string, string>? ParamDocs);

internal sealed record ExtractedType(
    string FullName,
    string Namespace,
    string ShortName,
    string Kind,
    string AssemblyName,
    string? BaseType,
    List<string> Interfaces,
    List<string> GenericParams,
    string? SummaryDoc,
    string? RemarksDoc,
    List<ExtractedMethod> Constructors,
    List<ExtractedProperty> Properties,
    List<ExtractedEvent> Events,
    List<ExtractedMethod> Methods,
    List<ExtractedField> PublicFields,
    List<ExtractedField> NotablePrivateFields,
    List<string> EnumValues);

internal sealed record QuestHeaderInfo(
    string IncludePath,
    string CppTypeName,
    List<(string FieldName, string OffsetHex)> FieldOffsets);

internal sealed record BsmlTagExtracted(
    string ClassName,
    List<string> Aliases,
    string? Summary);

internal sealed record BsmlHandlerProp(
    string HandlerClass,
    string TargetComponent,
    string PropName,
    List<string> Aliases);

internal static class Program
{
    private static readonly TargetSpec[] Targets =
    [
        // ======================== Beat Saber — Flow & UI ========================
        new("game-ui", "Beat Saber — Flow & UI", "MainFlowCoordinator", "Main",
            "Root menu FlowCoordinator. Holds `_avatarSystemCollection`, `_playerDataModel`, `_menuTransitionsHelper`, and dispatches Main Menu buttons via `HandleMainMenuViewControllerDidFinish`."),
        new("game-ui", "Beat Saber — Flow & UI", "SoloFreePlayFlowCoordinator", "Main",
            "Solo song selection FlowCoordinator (inherits `SinglePlayerLevelSelectionFlowCoordinator`)."),
        new("game-ui", "Beat Saber — Flow & UI", "MultiplayerModeSelectionFlowCoordinator", "Main",
            "Vanilla Multiplayer entry screen (Online mode picker). Great reference when building custom multiplayer hubs or reusing native mode selection."),
        new("game-ui", "Beat Saber — Flow & UI", "LobbySetupViewController", "Main",
            "Vanilla multiplayer center lobby view (`_beatmapSelectionView`, `_modifiersSelectionView`, `_startGameReadyButton`, `_cancelGameUnreadyButton`). Often reused for native-looking custom lobbies."),
        new("game-ui", "Beat Saber — Flow & UI", "ServerPlayerListViewController", "Main",
            "Vanilla multiplayer right-hand player roster panel. Reusing it requires guarding `DidActivate`/`DidDeactivate` when no vanilla `ILobbyPlayersDataModel` is bound."),
        new("game-ui", "Beat Saber — Flow & UI", "GameServerPlayersTableView", "Main",
            "Table view rendered inside `ServerPlayerListViewController` listing players, suggested songs, and modifiers."),
        new("game-ui", "Beat Saber — Flow & UI", "LevelSelectionFlowCoordinator", "Main",
            "Base FlowCoordinator for Beat Saber's native song browser (`LevelSelectionNavigationController`). Use `Setup(State)` to preselect a level and characteristic."),
        new("game-ui", "Beat Saber — Flow & UI", "LevelSelectionNavigationController", "Main",
            "Hosts the level pack bar, level collection list, and level detail view inside `LevelSelectionFlowCoordinator`."),
        new("game-ui", "Beat Saber — Flow & UI", "LevelCollectionNavigationController", "Main",
            "Manages `LevelCollectionViewController` and `StandardLevelDetailViewController`."),
        new("game-ui", "Beat Saber — Flow & UI", "LevelCollectionViewController", "Main",
            "Scrollable list of songs in a pack (`didSelectLevelEvent`)."),
        new("game-ui", "Beat Saber — Flow & UI", "StandardLevelDetailViewController", "Main",
            "Right-hand song detail panel showing cover art, difficulty picker, Play/Practice buttons, and stats."),
        new("game-ui", "Beat Saber — Flow & UI", "StandardLevelDetailView", "Main",
            "Inner MonoBehaviour of `StandardLevelDetailViewController` exposing `_beatmapDifficultySegmentedControlController`, `_beatmapCharacteristicSegmentedControlController`, and `_actionButton`."),
        new("game-ui", "Beat Saber — Flow & UI", "GameplaySetupViewController", "Main",
            "Left-hand Gameplay Setup tabs (`Player Settings`, `Modifiers`, `Environments`, `Colors`, plus BSML's `Mods` tab)."),
        new("game-ui", "Beat Saber — Flow & UI", "GameplayModifiersPanelController", "Main",
            "Controls Beat Saber's modifier toggles (`GameplayModifiers`) and raises `didChangeGameplayModifiersEvent`."),
        new("game-ui", "Beat Saber — Flow & UI", "GameplayModifierToggle", "Main",
            "Individual modifier toggle tile inside `GameplayModifiersPanelController`."),
        new("game-ui", "Beat Saber — Flow & UI", "MainMenuViewController", "Main",
            "Main menu buttons (`Solo`, `Online`, `Party`, `Campaign`, `Options`, `Quit`). Hook `MainFlowCoordinator.HandleMainMenuViewControllerDidFinish` to intercept button clicks."),
        new("game-ui", "Beat Saber — Flow & UI", "ResultsViewController", "Main",
            "Post-song results screen displaying score, rank, combo, and Continue/Restart actions."),
        new("game-ui", "Beat Saber — Flow & UI", "LevelBar", "Main",
            "Compact Beat Saber song header bar (cover image, title, author, difficulty/characteristic badge)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.FlowCoordinator", "HMUI",
            "Core navigation container coordinating Left, Center (Main), Right, Top, and Bottom `ViewController` screens. Always present/dismiss child FlowCoordinators via `PresentFlowCoordinator` / `DismissFlowCoordinator`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.ViewController", "HMUI",
            "Base class for all Beat Saber UI screens. Override `DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling)` and `DidDeactivate(removedFromHierarchy, screenSystemDisabling)`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.NavigationController", "HMUI",
            "Stacks multiple `ViewController`s horizontally or vertically inside one `HMUI.Screen`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.Screen", "HMUI",
            "Curved world-space canvas host (`LeftScreen`, `MainScreen`, `RightScreen`) that presents one root `ViewController`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.ScreenSystem", "HMUI",
            "Holds references to all 5 menu screens (`mainScreen`, `leftScreen`, `rightScreen`, `bottomScreen`, `topScreen`) and the `TitleViewController`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.HierarchyManager", "HMUI",
            "Root manager that drives the active `FlowCoordinator` hierarchy."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.CurvedCanvasSettings", "HMUI",
            "Controls Beat Saber's curved UI canvas radius (`SetRadius`). Set `0` for flat floating panels."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.CurvedTextMeshPro", "HMUI",
            "Beat Saber's curved TextMeshProUGUI subclass used across all native and BSML UI text."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.ImageView", "HMUI",
            "Curved UI Image component with skew (`_skew`) and gradient support (`_gradient`, `_color0`, `_color1`)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.TextSegmentedControl", "HMUI",
            "Native horizontal pill tab bar (e.g. Easy / Normal / Hard / Expert / Expert+ or Lobby / Global tabs)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.IconSegmentedControl", "HMUI",
            "Native icon-only segmented tab control (e.g. characteristic selector)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.TableView", "HMUI",
            "Virtualized scrollable list widget requiring an `IDataSource` (`CellSize`, `NumberOfCells`, `CellForIdx`)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.TableCell", "HMUI",
            "Base class for reusable cells inside `HMUI.TableView`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.ScrollView", "HMUI",
            "Beat Saber's VR pointer + joystick scroll container with Up/Down page buttons."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.HoverHint", "HMUI",
            "Tooltip component shown when pointing a VR controller laser at a UI element."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.ModalView", "HMUI",
            "Overlay modal dialog anchored to a `ViewController` (`Show` / `Hide`)."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.SimpleTextDropdown", "HMUI",
            "Dropdown list selector used by BSML's `<dropdown-list-setting>`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.RangeValuesTextSlider", "HMUI",
            "Continuous/stepped VR slider backing BSML's `<slider-setting>`."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.InputFieldView", "HMUI",
            "Text input field paired with Beat Saber's in-VR keyboard."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.NoTransitionsButton", "HMUI",
            "Lightweight UI button without transition animations; often used for custom hoverable buttons."),
        new("game-ui", "Beat Saber — Flow & UI", "HMUI.Touchable", "HMUI",
            "Minimal raycast target component (needed so VR laser pointers hit a canvas/background)."),

        // ======================== Beat Saber — Levels & Audio ========================
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapLevel", "BeatmapCore",
            "1.35+ unified level model replacing `IPreviewBeatmapLevel`/`IBeatmapLevel`. Holds `levelID`, `songName`, `songAuthorName`, `songDuration`, `songTimeOffset`, `beatsPerMinute`, and `previewMediaData`."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapKey", "BeatmapCore",
            "Value-type key uniquely identifying a playable chart: `(BeatmapCharacteristicSO beatmapCharacteristic, BeatmapDifficulty difficulty, string levelId)`."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapLevelPack", "BeatmapCore",
            "Collection of `BeatmapLevel` entries (OST pack, DLC pack, or SongCore custom level pack)."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapLevelsModel", "Main",
            "Central catalog for looking up OST, DLC, and custom `BeatmapLevel` instances by `levelID` (`GetBeatmapLevel`, `GetLevelPack`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapCharacteristicSO", "BeatmapCore",
            "ScriptableObject representing a game mode characteristic (`Standard`, `OneSaber`, `NoArrows`, `90Degree`, `360Degree`, `Lawless`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapCharacteristicCollection", "Main",
            "Registry of all loaded `BeatmapCharacteristicSO` assets (`GetBeatmapCharacteristicBySerializedName`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapDifficulty", "BeatmapCore",
            "Enum: `Easy = 0`, `Normal = 1`, `Hard = 2`, `Expert = 3`, `ExpertPlus = 4`."),
        new("game-levels", "Beat Saber — Levels & Audio", "BeatmapBasicData", "BeatmapCore",
            "Per-difficulty chart metadata (NJS, offset, note count, bomb count, obstacle count, color scheme)."),
        new("game-levels", "Beat Saber — Levels & Audio", "IPreviewMediaData", "BeatmapCore",
            "Async loader for a level's cover sprite (`GetCoverSpriteAsync`) and audio clip (`GetPreviewAudioClip`). Note: for OST levels `GetPreviewAudioClip()` returns a ~12s clip, while custom levels return the full song."),
        new("game-levels", "Beat Saber — Levels & Audio", "SongPreviewPlayer", "Main",
            "Menu background audio crossfader (`CrossfadeTo`, `CrossfadeToDefault`). Used for song previews and synchronized lobby music."),
        new("game-levels", "Beat Saber — Levels & Audio", "MenuTransitionsHelper", "Main",
            "Primary entry point for launching solo (`StartStandardLevel`), multiplayer, tutorial, or campaign levels from the menu."),
        new("game-levels", "Beat Saber — Levels & Audio", "StandardLevelScenesTransitionSetupDataSO", "Main",
            "Scene transition asset populated by `MenuTransitionsHelper.StartStandardLevel`. Exposes `didFinishEvent` with `LevelCompletionResults`."),
        new("game-levels", "Beat Saber — Levels & Audio", "MultiplayerLevelScenesTransitionSetupDataSO", "Main",
            "Scene transition asset used by vanilla multiplayer gameplay."),
        new("game-levels", "Beat Saber — Levels & Audio", "GameplayCoreSceneSetupData", "Main",
            "Zenject scene setup data carrying `beatmapKey`, `beatmapLevel`, `gameplayModifiers`, `playerSpecificSettings`, `practiceSettings`, and `colorScheme`."),
        new("game-levels", "Beat Saber — Levels & Audio", "LevelCompletionResults", "Main",
            "End-of-level result summary (`modifiedScore`, `multipliedScore`, `maxCombo`, `goodCutsCount`, `badCutsCount`, `missedCount`, `levelEndStateType`, `rank`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "GameplayModifiers", "Core",
            "Immutable modifier set (`noFailOn0Energy`, `instaFail`, `batteryEnergy`, `disappearingArrows`, `ghostNotes`, `noBombs`, `noWalls`, `noArrows`, `songSpeed`, `strictAngles`, `proMode`, `zenMode`, `smallCubes`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "PracticeSettings", "Core",
            "Enables starting a level mid-song (`startSongTime`, `songSpeedMul`). Remember Beat Saber begins `kDelayBeforeStart` (1.0s) before `startSongTime`."),
        new("game-levels", "Beat Saber — Levels & Audio", "PlayerSpecificSettings", "Core",
            "Per-player preferences (`leftHanded`, `playerHeight`, `automaticPlayerHeight`, `sfxVolume`, `reduceDebris`, `noTextsAndHuds`, `advancedHud`, `noteJumpDurationTypeSettings`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "ColorScheme", "Core",
            "Saber, environment, boost, and obstacle color palette (`saberAColor`, `saberBColor`, `obstaclesColor`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "ColorSchemesSettings", "Main",
            "Stores the player's override color schemes (`GetOverrideColorScheme`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "OverrideEnvironmentSettings", "Main",
            "Stores the player's environment override preference."),
        new("game-levels", "Beat Saber — Levels & Audio", "EnvironmentInfoSO", "Main",
            "Descriptor for a Beat Saber lighting environment."),
        new("game-levels", "Beat Saber — Levels & Audio", "EnvironmentsListModel", "Main",
            "Lookup table of installed Beat Saber environments (`GetEnvironmentInfoBySerializedName`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "PlayerData", "Main",
            "Persisted player profile (`gameplayModifiers`, `playerSpecificSettings`, `colorSchemesSettings`, `overrideEnvironmentSettings`, `selectedAvatarSystemTypeId`, `favoritesLevelIds`)."),
        new("game-levels", "Beat Saber — Levels & Audio", "PlayerDataModel", "Main",
            "MonoBehaviour wrapper around `PlayerData` and `PlayerDataFileModel`."),
        new("game-levels", "Beat Saber — Levels & Audio", "PlayerDataFileModel", "Main",
            "Handles saving/loading `PlayerData.dat` and holds `_environmentsListModel`."),

        // ======================== Beat Saber — Gameplay & VR ========================
        new("game-gameplay", "Beat Saber — Gameplay & VR", "AudioTimeSyncController", "Main",
            "Master gameplay clock. **Key invariant (verified in 1.40.8 IL):** `SeekTo(offset)` sets `_songTime = _startSongTime + offset * timeScale` and `_audioSource.time = _songTime + _songTimeOffset + _audioLatency`; `Update()` subtracts `_songTimeOffset + _audioLatency` back out so `songTime` itself tracks the round clock directly."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "IAudioTimeSource", "Main",
            "Read-only gameplay clock interface (`songTime`, `songEndTime`, `songLength`, `isReady`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "GameSongController", "Main",
            "Controls gameplay audio playback (`StartSong`, `SeekTo`, `PauseSong`, `ResumeSong`, `StopSong`). Hook `StartSong(float)` to implement synchronized multiplayer start gates."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "StandardLevelGameplayManager", "Main",
            "Orchestrates solo/standard level start, pause, fail, and finish transitions."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "BeatmapObjectManager", "Main",
            "Central manager emitting `noteWasSpawnedEvent`, `noteWasDespawnedEvent`, `noteWasCutEvent`, and `noteWasMissedEvent`. Essential for score/replay/note-event streaming mods."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "BasicBeatmapObjectManager", "Main",
            "Default concrete implementation of `BeatmapObjectManager` in standard gameplay."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "NoteController", "Main",
            "Base controller for spawned notes (`noteData`, `Dissolve(float duration)`, `Hide(bool)`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "GameNoteController", "Main",
            "Standard sliceable note controller (`noteData`, `cuttableBySaber`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "BombNoteController", "Main",
            "Bomb note controller."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "NoteData", "BeatmapCore",
            "Immutable beatmap note record (`time`, `lineIndex`, `noteLineLayer`, `colorType`, `cutDirection`, `gameplayType`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "NoteCutInfo", "Main",
            "Detailed cut physics struct passed to `noteWasCutEvent` (`allIsOK`, `speedOK`, `directionOK`, `saberTypeOK`, `wasCutTooSoon`, `saberSpeed`, `cutDistanceToCenter`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "ObstacleController", "Main",
            "Wall obstacle controller during gameplay."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SliderController", "Main",
            "Arc/Chain slider controller during gameplay."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "ScoreController", "Main",
            "Tracks live gameplay score (`multipliedScore`, `modifiedScore`, `immediateMaxPossibleModifiedScore`, `scoreDidChangeEvent`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "IScoreController", "Main",
            "Interface for live score queries and `scoringForNoteFinishedEvent`."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "ComboController", "Main",
            "Tracks current combo and max combo (`comboDidChangeEvent`, `comboBreakingEventHappenedEvent`, `_combo`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "GameEnergyCounter", "Main",
            "Tracks health bar energy `0..1` (`energy`, `gameEnergyDidReach0Event`, `gameEnergyDidChangeEvent`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "PauseController", "Main",
            "Handles opening/closing the pause menu (`Pause`, `HandlePauseMenuManagerDidPressContinueButton`, `didPauseEvent`, `didResumeEvent`, `_paused`). Hook `Pause()` to keep audio running in multiplayer."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "PauseMenuManager", "Main",
            "In-level pause overlay (`ShowMenu`, `ContinueButtonPressed`, `RestartButtonPressed`, `MenuButtonPressed`, `_restartButton`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "GamePause", "Main",
            "Low-level pause coordinator (`Pause`, `WillResume`, `Resume`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "StandardLevelReturnToMenuController", "Main",
            "Cleanly exits an active standard level back to the menu (`ReturnToMenu()`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SaberManager", "Main",
            "Owns `leftSaber` / `rightSaber` and exposes `disableSabers` (cleanly disables cutting & hides local sabers — works even with Lapiz/Qosmetics custom sabers!)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "Saber", "Main",
            "Individual saber component (`saberType`, `saberBladeTopPos`, `saberBladeBottomPos`, `movementData`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SaberModelContainer", "Main",
            "Instantiates the local saber's `SaberModelController` prefab (`_saberModelControllerPrefab`, `_saber`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SaberModelController", "Main",
            "Visual saber mesh + trail controller (`Init`, `InitColor`, `_saberTrail`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SaberTrail", "Main",
            "Ribbon trail renderer behind a saber blade (`Setup(Color, IBladeMovementData)`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "SaberMovementData", "Main",
            "Ring buffer of recent blade top/bottom positions (`AddNewData`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "PlayerTransforms", "Main",
            "Tracks head and left/right hand transforms in both world and pseudo-local room space (`headPseudoLocalPos`, `leftHandPseudoLocalPos`, `rightHandPseudoLocalPos`, `_originTransform`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "VRCenterAdjust", "Main",
            "Applies Beat Saber's Room Adjust (`center` + `rotation`) as a local offset on `Origin`. Wrapping `Origin` in a parent `SpectatorRig` preserves Room Adjust automatically."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "VRController", "Main",
            "Tracked VR controller input (`node`, `triggerValue`, `verticalAxisValue`, `position`, `rotation`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "ColorManager", "Main",
            "Resolves active note, saber, and obstacle colors for the current level (`ColorForSaberType`, `ColorForType`)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "CoreGameHUDController", "Main",
            "Controls gameplay HUD panels (combo, multiplier, energy bar, song progress)."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "BeatmapCallbacksController", "Main",
            "Beatmap event/note callback scheduler synchronized to `IAudioTimeSource`."),
        new("game-gameplay", "Beat Saber — Gameplay & VR", "BeatmapObjectSpawnController", "Main",
            "Computes note jump speed, half jump duration, and spawns notes/obstacles."),

        // ======================== Beat Saber — Avatars & Multiplayer ========================
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.AvatarSystemCollection", "BeatSaber.AvatarCore",
            "Registry of installed avatar systems (`BeatAvatarSystem`, etc.). Captured via Zenject on PC or `MainFlowCoordinator._avatarSystemCollection` on Quest (only after main menu is active!)."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.IAvatarSystem", "BeatSaber.AvatarCore",
            "Avatar system factory (`InstantiateAvatar`, `GetMultiplayerAvatarsData`, `__GetRandomizedMultiplayerAvatarsData`). Passing `container: null` uses the adapter's own container."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.IAvatarSystemMetadata", "BeatSaber.AvatarCore",
            "Exposes `typeIdentifier` (`AvatarSystemIdentifier`) and `avatarCreated` task."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.Avatar", "BeatSaber.AvatarCore",
            "Instantiated multiplayer avatar MonoBehaviour (`SetVisualDataProvider`, `UpdateAvatarFromPose`, `SetLightColor`)."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.AvatarDisplayContext", "BeatSaber.AvatarCore",
            "Enum selecting avatar prefab variant (`UI`, `MultiplayerLobby`, `MultiplayerGameplay`, `MultiplayerResults`, `MultiplayerBigAvatar`)."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.AvatarPoseData", "BeatSaber.AvatarCore",
            "Struct bundling `headPose`, `leftHandPose`, and `rightHandPose` (`UnityEngine.Pose`)."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.AvatarSystemIdentifier", "BeatSaber.AvatarCore",
            "String identifier + deterministic uint32 hash identifying an avatar system."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.AvatarCore.StaticAvatarVisualDataProvider", "BeatSaber.AvatarCore",
            "Wraps a `MultiplayerAvatarsData` struct as an `IAvatarVisualDataProvider` to apply a remote player's look to an instantiated `Avatar`."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.BeatAvatarSDK.BeatAvatarPoseController", "BeatSaber.BeatAvatarSDK",
            "Drives an instantiated BeatAvatar's head, torso, and hands via `UpdateTransforms(headPos, leftPos, rightPos, headRot, leftRot, rightRot)`."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.BeatAvatarSDK.BeatAvatarVisualController", "BeatSaber.BeatAvatarSDK",
            "Applies `AvatarData` meshes, colors, glasses, facial hair, and clothing to a BeatAvatar."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.BeatAvatarSDK.AvatarDataModel", "BeatSaber.BeatAvatarSDK",
            "Holds the local player's `AvatarData` and raises `didChangeAvatarDataEvent` when edited."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.BeatAvatarSDK.AvatarData", "BeatSaber.BeatAvatarSDK",
            "Full BeatAvatar customization record (head/hair/hands/clothes IDs & colors)."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "BeatSaber.BeatAvatarAdapter.BeatAvatarSystem", "BeatSaber.BeatAvatarAdapter",
            "Concrete `IAvatarSystem` for classic Beat Saber robot avatars. Works 100% offline on both PC and modded Quest."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "MultiplayerAvatarData", "BGNetCore",
            "Single avatar system entry `(uint avatarTypeIdentifierHash, byte[] data)` serialized across the network."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "MultiplayerAvatarsData", "BGNetCore",
            "Collection of `MultiplayerAvatarData` entries plus supported-type Bloom filter."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "MultiplayerIntroCountdown", "Main",
            "Vanilla 3D multiplayer `READY / SET / GO` countdown prefab (`Addressables` key `Assets/Prefabs/Multiplayer/MultiplayerIntroCountdown.prefab`) with built-in audio clips."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "MultiplayerSpectatorController", "Main",
            "Beat Saber's native spectator controller — moves the spectator rig by reparenting `_transform` onto each spectating spot."),
        new("game-multiplayer", "Beat Saber — Avatars & Multiplayer", "MultiplayerLobbyController", "Main",
            "Controls vanilla multiplayer lobby avatar placement and lighting."),

        // ======================== BSML API (PC & Quest) ========================
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.BSMLParser", "BSML",
            "Core BSML XML parser (`Parse(string content, GameObject parent, object host)`).",
            "Quest-BSML: `BSML::parse_and_construct(xml, parent, host)` (`#include \"bsml/shared/BSML.hpp\"`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.BeatSaberUI", "BSML",
            "Helper methods for creating ViewControllers, FlowCoordinators, and TextMeshProUGUI components.",
            "Quest-BSML: `BSML::Helpers::CreateViewController<T>()`, `CreateFlowCoordinator<T>()`, `BSML::Lite::CreateText(...)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.FloatingScreen.FloatingScreen", "BSML",
            "World-space curved/flat floating UI screen (`CreateFloatingScreen`, `SetRootViewController`, `ShowHandle`).",
            "Quest-BSML: `BSML::FloatingScreen::CreateFloatingScreen(...)` (`#include \"bsml/shared/BSML/FloatingScreen/FloatingScreen.hpp\"`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.ViewControllers.BSMLAutomaticViewController", "BSML",
            "Base ViewController that automatically parses the `[ViewDefinition(...)]` BSML resource on `DidActivate`.",
            "Quest-BSML: subclass `HMUI::ViewController` via `DECLARE_CLASS_CODEGEN` and call `BSML::parse_and_construct` on `firstActivation`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.ViewControllers.BSMLViewController", "BSML",
            "Base ViewController with `Content` property and `INotifyPropertyChanged` support (`NotifyPropertyChanged`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Settings.BSMLSettings", "BSML",
            "Registers a mod settings tab inside Beat Saber's `Mod Settings` menu (`AddSettingsMenu`).",
            "Quest-BSML: `BSML::Register::RegisterSettingsMenu<T>(name)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.MenuButtons.MenuButtons", "BSML",
            "Registers buttons in Beat Saber's left-hand `Mods` main menu panel (`RegisterButton`).",
            "Quest-BSML: `BSML::Register::RegisterMainMenu<T>(title, subTitle, tooltip)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.MenuButtons.MenuButton", "BSML",
            "Descriptor for one entry registered with `MenuButtons`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.GameplaySetup.GameplaySetup", "BSML",
            "Registers custom tabs inside the left-hand Gameplay Setup screen (`AddTab`).",
            "Quest-BSML: `BSML::Register::RegisterGameplaySetupTab<T>(name)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.CustomListTableData", "BSML",
            "Standard BSML `<list>` data source backing icon + title + subtext rows (`Data`, `TableView.ReloadData()`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.CustomCellListTableData", "BSML",
            "Custom BSML `<custom-list>` where each row is rendered from its own nested BSML template."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.ToggleSetting", "BSML",
            "Backing component for `<toggle-setting>` / `<checkbox-setting>`.",
            "Quest-BSML: `BSML::Lite::CreateToggle(parent, text, value, onClick)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.SliderSetting", "BSML",
            "Backing component for `<slider-setting>` (supports `integer-only`, `min`, `max`, `increment`, `formatter`).",
            "Quest-BSML: `BSML::Lite::CreateSliderSetting(...)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.IncrementSetting", "BSML",
            "Backing component for `<increment-setting>` (`<` / `>` stepper control)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.ListSetting", "BSML",
            "Backing component for `<list-setting>` (`<` / `>` selector over `List<object>`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.DropDownListSetting", "BSML",
            "Backing component for `<dropdown-list-setting>`.",
            "Quest-BSML: `BSML::Lite::CreateDropdown(parent, text, value, options, onChange)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.StringSetting", "BSML",
            "Backing component for `<string-setting>` (opens Beat Saber's VR keyboard).",
            "Quest-BSML: `BSML::Lite::CreateStringSetting(parent, text, value, onChange)`."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.Settings.ColorSetting", "BSML",
            "Backing component for `<color-setting>` (RGB color picker modal)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Components.ModalKeyboard", "BSML",
            "Programmatic in-VR keyboard modal (`<modal-keyboard>`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Tags.BSMLTag", "BSML",
            "Abstract base class for custom BSML XML tags (`Aliases`, `CreateObject(Transform)`)."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.TypeHandlers.TypeHandler", "BSML",
            "Base attribute handler mapping BSML XML attributes onto Unity component properties."),
        new("bsml", "BSML API (PC & Quest)", "BeatSaberMarkupLanguage.Utilities", "BSML",
            "Sprite/texture loading helpers (`LoadSpriteRaw`, `FindSpriteCached`, `GetResource`)."),

        // ======================== SiraUtil API (PC) ========================
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Zenject.Zenjector", "SiraUtil",
            "Entry point injected into `[Init]` of a BSIPA plugin to register Zenject installers (`Install(Location, ...)`, `UseLogger`, `UseMetadataBinder`)."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Zenject.Location", "SiraUtil",
            "Flags enum targeting Beat Saber's Zenject containers (`App`, `Menu`, `StandardPlayer`, `CampaignPlayer`, `MultiPlayer`, `Player`, `GameCore`, `AlwaysMultiPlayer`)."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Affinity.IAffinity", "SiraUtil",
            "Marker interface for DI-managed Harmony patches that automatically patch/unpatch with the Zenject container's lifetime."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Affinity.AffinityPatchAttribute", "SiraUtil",
            "Declares the target type and method for an `IAffinity` patch."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Affinity.AffinityPrefixAttribute", "SiraUtil",
            "Marks a method as a Harmony prefix inside an `IAffinity` class (return `false` to skip original)."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Affinity.AffinityPostfixAttribute", "SiraUtil",
            "Marks a method as a Harmony postfix inside an `IAffinity` class."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Logging.SiraLog", "SiraUtil",
            "Injectable structured logger backed by IPA.Logging (`Info`, `Debug`, `Warn`, `Error`, `Critical`)."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Submissions.Submission", "SiraUtil",
            "Disables leaderboard score submission (`DisableScoreSubmission(string source, params string[] reasons)`) for modified/multiplayer gameplay."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Sabers.SaberModelManager", "SiraUtil",
            "Manages custom saber color overrides and `SaberModelController` instances."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Sabers.SiraSaberFactory", "SiraUtil",
            "Factory for spawning extra `SiraSaber` instances with custom saber models."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Sabers.SiraSaber", "SiraUtil",
            "Wrapper around a dynamically spawned saber."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Web.IHttpService", "SiraUtil",
            "Injectable async HTTP client (`GetAsync`, `PostAsync`, `SendAsync`) with automatic User-Agent and cancellation support."),
        new("sirautil", "SiraUtil API (PC)", "SiraUtil.Web.IHttpResponse", "SiraUtil",
            "HTTP response abstraction returned by `IHttpService`."),

        // ======================== SongCore API (PC & Quest) ========================
        new("songcore", "SongCore API (PC & Quest)", "SongCore.Loader", "SongCore",
            "Manages custom beatmap loading, caching, and refreshing (`Instance.RefreshSongs`, `GetLevelById`, `GetLevelByHash`, `SongsLoadedEvent`).",
            "Quest SongCore: `SongCore::API::Loading::RefreshSongs()`, `GetLevelByHash(hash)`, `SongCore::SongLoader::RuntimeSongLoader::get_instance()`.") ,
        new("songcore", "SongCore API (PC & Quest)", "SongCore.Collections", "SongCore",
            "Static lookup helpers for custom level hashes, extra song data, and capability requirements (`RetrieveExtraSongData`, `GetCustomLevelHash`, `RegisterCapability`).",
            "Quest SongCore: `SongCore::API::Capabilities::RegisterCapability(name)`.") ,
        new("songcore", "SongCore API (PC & Quest)", "SongCore.Data.ExtraSongData", "SongCore",
            "Parsed custom `Info.dat` `_customData` (requirements, suggestions, contributor list, custom colors, warnings)."),
        new("songcore", "SongCore API (PC & Quest)", "SongCore.Utilities.Hashing", "SongCore",
            "Computes Beat Saber custom level SHA-1 hashes (`GetCustomLevelHash`)."),
        new("songcore", "SongCore API (PC & Quest)", "SongCore.Plugin", "SongCore",
            "SongCore BSIPA plugin entry point."),
    ];

    public static int Main(string[] args)
    {
        string bsDir = "/home/CodeProjects/BeatSaber-1.40.8";
        string questIncludes = "/home/CodeProjects/XC-BeatSaber/quest/xc-core/extern/includes";
        string outDir = "src/content/docs/api";

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--bs-dir") bsDir = args[++i];
            else if (args[i] == "--quest-includes") questIncludes = args[++i];
            else if (args[i] == "--out") outDir = args[++i];
        }

        Console.WriteLine($"Beat Saber dir : {bsDir}");
        Console.WriteLine($"Quest includes : {questIncludes}");
        Console.WriteLine($"Output dir     : {outDir}");

        var dllDirs = new[]
        {
            Path.Combine(bsDir, "Beat Saber_Data", "Managed"),
            Path.Combine(bsDir, "Plugins"),
            Path.Combine(bsDir, "Libs"),
        }.Where(Directory.Exists).ToArray();

        // Load XML docs for any DLL that ships an adjacent .xml file (e.g., BSML.xml, SiraUtil.xml)
        var xmlDocs = new Dictionary<string, XmlMemberDoc>(StringComparer.Ordinal);
        foreach (string dir in dllDirs)
        {
            foreach (string xmlPath in Directory.EnumerateFiles(dir, "*.xml"))
            {
                LoadXmlDocs(xmlPath, xmlDocs);
            }
        }
        Console.WriteLine($"Loaded {xmlDocs.Count} XML doc entries.");

        // Index all DLLs by assembly short name
        var dllPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string dir in dllDirs)
        {
            foreach (string dll in Directory.EnumerateFiles(dir, "*.dll"))
            {
                string name = Path.GetFileNameWithoutExtension(dll);
                dllPaths.TryAdd(name, dll);
            }
        }

        // Index Quest bs-cordl headers for dual-platform cross-referencing
        string cordlRoot = Path.Combine(questIncludes, "bs-cordl", "include");
        var questHeaders = IndexQuestHeaders(cordlRoot);
        Console.WriteLine($"Indexed {questHeaders.Count} Quest bs-cordl header files.");

        // Extract requested curated types
        Directory.CreateDirectory(outDir);
        var byCategory = new Dictionary<string, List<(TargetSpec Spec, ExtractedType Type, QuestHeaderInfo? Quest)>>();
        int missing = 0;

        foreach (TargetSpec spec in Targets)
        {
            ExtractedType? extracted = FindAndExtractType(spec, dllPaths, xmlDocs);
            if (extracted == null)
            {
                Console.WriteLine($"  [WARN] Type not found: {spec.TypeName} (preferred: {spec.PreferredAssembly})");
                missing++;
                continue;
            }

            QuestHeaderInfo? questInfo = LookupQuestHeader(extracted, cordlRoot, questHeaders);

            string catDir = Path.Combine(outDir, spec.CategoryDir);
            Directory.CreateDirectory(catDir);
            string slug = ToSlug(extracted.FullName);
            string mdPath = Path.Combine(catDir, $"{slug}.mdx");
            File.WriteAllText(mdPath, RenderTypeMdx(spec, extracted, questInfo));

            if (!byCategory.TryGetValue(spec.CategoryDir, out var list))
            {
                list = [];
                byCategory[spec.CategoryDir] = list;
            }
            list.Add((spec, extracted, questInfo));
        }

        // Generate API root index page
        File.WriteAllText(Path.Combine(outDir, "index.mdx"), RenderApiIndex(byCategory));

        // Extract BSML tag & TypeHandler inventory for the BSML tags reference page
        if (dllPaths.TryGetValue("BSML", out string? bsmlDll))
        {
            var (tags, handlers) = ExtractBsmlInventory(bsmlDll, xmlDocs);
            string bsmlReportPath = Path.Combine(Path.GetDirectoryName(outDir) ?? outDir, "bsml", "_extracted_bsml_summary.json");
            Directory.CreateDirectory(Path.GetDirectoryName(bsmlReportPath)!);
            WriteBsmlTagsMdx(
                Path.Combine(Path.GetDirectoryName(outDir) ?? outDir, "bsml", "tags-reference.mdx"),
                tags,
                handlers);
            Console.WriteLine($"Extracted {tags.Count} BSML tags and {handlers.Count} BSML TypeHandlers.");
        }

        int totalGenerated = byCategory.Values.Sum(v => v.Count);
        Console.WriteLine($"Done! Generated {totalGenerated} curated API reference pages ({missing} not found).");
        return 0;
    }

    private static void LoadXmlDocs(string xmlPath, Dictionary<string, XmlMemberDoc> target)
    {
        try
        {
            var doc = XDocument.Load(xmlPath);
            var members = doc.Root?.Element("members")?.Elements("member");
            if (members == null) return;
            foreach (var m in members)
            {
                string? name = m.Attribute("name")?.Value;
                if (string.IsNullOrWhiteSpace(name)) continue;
                string? summary = CleanXmlText(m.Element("summary"));
                string? remarks = CleanXmlText(m.Element("remarks"));
                string? returns = CleanXmlText(m.Element("returns"));
                var paramDocs = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var p in m.Elements("param"))
                {
                    string? pName = p.Attribute("name")?.Value;
                    string? pText = CleanXmlText(p);
                    if (!string.IsNullOrWhiteSpace(pName) && !string.IsNullOrWhiteSpace(pText))
                    {
                        paramDocs[pName] = pText;
                    }
                }
                target[name] = new XmlMemberDoc(summary, remarks, returns, paramDocs);
            }
        }
        catch
        {
            // Ignore unreadable XML docs
        }
    }

    private static string? CleanXmlText(XElement? el)
    {
        if (el == null) return null;
        var sb = new StringBuilder();
        foreach (var node in el.Nodes())
        {
            if (node is XText t)
            {
                sb.Append(t.Value);
            }
            else if (node is XElement child)
            {
                if (child.Name.LocalName == "see" || child.Name.LocalName == "seealso")
                {
                    string? cref = child.Attribute("cref")?.Value ?? child.Attribute("langword")?.Value;
                    if (!string.IsNullOrEmpty(cref))
                    {
                        string clean = cref.Length > 2 && cref[1] == ':' ? cref[2..] : cref;
                        int lastDot = clean.LastIndexOf('.');
                        if (lastDot >= 0 && lastDot + 1 < clean.Length) clean = clean[(lastDot + 1)..];
                        sb.Append('`').Append(clean).Append('`');
                    }
                }
                else if (child.Name.LocalName == "paramref" || child.Name.LocalName == "typeparamref")
                {
                    string? pn = child.Attribute("name")?.Value;
                    if (!string.IsNullOrEmpty(pn)) sb.Append('`').Append(pn).Append('`');
                }
                else if (child.Name.LocalName == "c")
                {
                    sb.Append('`').Append(child.Value.Trim()).Append('`');
                }
                else
                {
                    sb.Append(CleanXmlText(child));
                }
            }
        }
        string result = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        return string.IsNullOrEmpty(result) ? null : result;
    }

    private static Dictionary<string, string> IndexQuestHeaders(string cordlRoot)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(cordlRoot)) return map;
        foreach (string file in Directory.EnumerateFiles(cordlRoot, "*.hpp", SearchOption.AllDirectories))
        {
            string fileName = Path.GetFileName(file);
            if (fileName.StartsWith("zzzz__", StringComparison.Ordinal)) continue;
            string rel = Path.GetRelativePath(cordlRoot, file).Replace('\\', '/');
            map[rel] = file;
        }
        return map;
    }

    private static QuestHeaderInfo? LookupQuestHeader(
        ExtractedType type,
        string cordlRoot,
        Dictionary<string, string> questHeaders)
    {
        string nsPath = string.IsNullOrEmpty(type.Namespace)
            ? "GlobalNamespace"
            : type.Namespace.Replace('.', '/');
        string cleanShort = type.ShortName.Replace('`', '_');
        string rel = $"{nsPath}/{cleanShort}.hpp";
        if (!questHeaders.TryGetValue(rel, out string? fullPath))
        {
            return null;
        }

        string defFile = Path.Combine(
            Path.GetDirectoryName(fullPath) ?? cordlRoot,
            $"zzzz__{cleanShort}_def.hpp");

        string cppNs = nsPath.Replace('/', ':').Replace(":", "::");
        string cppType = $"::{cppNs}::{cleanShort}";
        var offsets = new List<(string, string)>();

        if (File.Exists(defFile))
        {
            string text = File.ReadAllText(defFile);
            string exactTypePattern = Regex.Escape(cppType.TrimStart(':'));
            var rx = new Regex(
                $@"static_assert\(offsetof\((?:::)?{exactTypePattern}\s*,\s*___([A-Za-z0-9_<>]+)\)\s*==\s*(0x[0-9a-fA-F]+)",
                RegexOptions.Compiled);
            foreach (Match m in rx.Matches(text))
            {
                string fName = m.Groups[1].Value;
                if (fName.StartsWith("_", StringComparison.Ordinal) || offsets.Count < 16)
                {
                    offsets.Add((fName, m.Groups[2].Value));
                }
                if (offsets.Count >= 24) break;
            }
        }

        return new QuestHeaderInfo(rel, cppType, offsets);
    }

    private static ExtractedType? FindAndExtractType(
        TargetSpec spec,
        Dictionary<string, string> dllPaths,
        Dictionary<string, XmlMemberDoc> xmlDocs)
    {
        IEnumerable<KeyValuePair<string, string>> searchOrder =
            spec.PreferredAssembly != null && dllPaths.TryGetValue(spec.PreferredAssembly, out string? prefPath)
                ? new[] { new KeyValuePair<string, string>(spec.PreferredAssembly, prefPath) }
                    .Concat(dllPaths.Where(kv => !kv.Key.Equals(spec.PreferredAssembly, StringComparison.OrdinalIgnoreCase)))
                : dllPaths;

        foreach (var (asmName, path) in searchOrder)
        {
            var found = TryExtractFromAssembly(path, asmName, spec.TypeName, xmlDocs);
            if (found != null) return found;
        }
        return null;
    }

    private static ExtractedType? TryExtractFromAssembly(
        string dllPath,
        string asmName,
        string targetFullName,
        Dictionary<string, XmlMemberDoc> xmlDocs)
    {
        using var fs = File.OpenRead(dllPath);
        using var pe = new PEReader(fs);
        if (!pe.HasMetadata) return null;
        var mr = pe.GetMetadataReader();
        var sigProvider = new FriendlySignatureProvider();

        foreach (var th in mr.TypeDefinitions)
        {
            var td = mr.GetTypeDefinition(th);
            string fullName = GetTypeDefFullName(mr, td);
            if (!fullName.Equals(targetFullName, StringComparison.Ordinal))
            {
                continue;
            }

            string ns = mr.GetString(td.Namespace);
            string name = mr.GetString(td.Name);
            string baseType = td.BaseType.IsNil ? "" : ResolveEntityName(mr, td.BaseType);
            string kind = (td.Attributes & TypeAttributes.Interface) != 0
                ? "interface"
                : baseType == "System.Enum"
                    ? "enum"
                    : baseType == "System.ValueType"
                        ? "struct"
                        : baseType == "System.MulticastDelegate"
                            ? "delegate"
                            : "class";

            var genericParams = new List<string>();
            foreach (var gph in td.GetGenericParameters())
            {
                genericParams.Add(mr.GetString(mr.GetGenericParameter(gph).Name));
            }

            var interfaces = new List<string>();
            foreach (var ih in td.GetInterfaceImplementations())
            {
                var iface = mr.GetInterfaceImplementation(ih);
                interfaces.Add(ResolveEntityName(mr, iface.Interface));
            }

            string xmlTypeKey = "T:" + fullName.Replace('+', '.');
            xmlDocs.TryGetValue(xmlTypeKey, out var typeDoc);

            var methodMap = new Dictionary<MethodDefinitionHandle, ExtractedMethod>();
            var propAccessorHandles = new HashSet<MethodDefinitionHandle>();
            var eventAccessorHandles = new HashSet<MethodDefinitionHandle>();

            var properties = new List<ExtractedProperty>();
            foreach (var ph in td.GetProperties())
            {
                var p = mr.GetPropertyDefinition(ph);
                string pName = mr.GetString(p.Name);
                var acc = p.GetAccessors();
                bool isPublic = false;
                bool isStatic = false;
                if (!acc.Getter.IsNil)
                {
                    propAccessorHandles.Add(acc.Getter);
                    var gm = mr.GetMethodDefinition(acc.Getter);
                    isPublic |= (gm.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
                    isStatic |= (gm.Attributes & MethodAttributes.Static) != 0;
                }
                if (!acc.Setter.IsNil)
                {
                    propAccessorHandles.Add(acc.Setter);
                    var sm = mr.GetMethodDefinition(acc.Setter);
                    isPublic |= (sm.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
                    isStatic |= (sm.Attributes & MethodAttributes.Static) != 0;
                }
                if (!isPublic) continue;

                string pType = p.DecodeSignature(sigProvider, genericContext: genericParams).ReturnType;
                xmlDocs.TryGetValue($"P:{fullName.Replace('+', '.')}.{pName}", out var pDoc);
                properties.Add(new ExtractedProperty(pName, pType, !acc.Getter.IsNil, !acc.Setter.IsNil, isStatic, pDoc?.Summary));
            }

            var events = new List<ExtractedEvent>();
            foreach (var eh in td.GetEvents())
            {
                var ev = mr.GetEventDefinition(eh);
                string eName = mr.GetString(ev.Name);
                var acc = ev.GetAccessors();
                bool isPublic = false;
                bool isStatic = false;
                if (!acc.Adder.IsNil)
                {
                    eventAccessorHandles.Add(acc.Adder);
                    var am = mr.GetMethodDefinition(acc.Adder);
                    isPublic |= (am.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;
                    isStatic |= (am.Attributes & MethodAttributes.Static) != 0;
                }
                if (!acc.Remover.IsNil)
                {
                    eventAccessorHandles.Add(acc.Remover);
                }
                if (!isPublic) continue;

                string eType = ResolveEntityName(mr, ev.Type);
                xmlDocs.TryGetValue($"E:{fullName.Replace('+', '.')}.{eName}", out var eDoc);
                events.Add(new ExtractedEvent(eName, eType, isStatic, eDoc?.Summary));
            }

            var constructors = new List<ExtractedMethod>();
            var methods = new List<ExtractedMethod>();
            foreach (var mh in td.GetMethods())
            {
                if (propAccessorHandles.Contains(mh) || eventAccessorHandles.Contains(mh)) continue;
                var m = mr.GetMethodDefinition(mh);
                string mName = mr.GetString(m.Name);
                if (mName.StartsWith("<", StringComparison.Ordinal)) continue; // compiler-generated lambdas
                var accessMask = m.Attributes & MethodAttributes.MemberAccessMask;
                string access = accessMask switch
                {
                    MethodAttributes.Public => "public",
                    MethodAttributes.Family => "protected",
                    MethodAttributes.FamORAssem => "protected internal",
                    MethodAttributes.Assembly => "internal",
                    _ => "private",
                };

                bool isCtor = mName == ".ctor";
                if (mName == ".cctor") continue;

                // Include public, protected, and key Unity/Beat Saber lifecycle methods (Awake/Start/Update/DidActivate/etc.)
                bool isUnityHook = mName is "Awake" or "Start" or "OnEnable" or "OnDisable" or "OnDestroy" or "Update" or "LateUpdate"
                    or "DidActivate" or "DidDeactivate" or "BackButtonWasPressed" or "HandleMainMenuViewControllerDidFinish";
                if (access is not ("public" or "protected" or "protected internal") && !isUnityHook) continue;

                var mGenericParams = new List<string>(genericParams);
                foreach (var gph in m.GetGenericParameters())
                {
                    mGenericParams.Add(mr.GetString(mr.GetGenericParameter(gph).Name));
                }

                var sig = m.DecodeSignature(sigProvider, mGenericParams);
                var paramNames = new Dictionary<int, (string Name, ParameterAttributes Attrs)>();
                foreach (var paramH in m.GetParameters())
                {
                    var pr = mr.GetParameter(paramH);
                    if (pr.SequenceNumber > 0)
                    {
                        paramNames[pr.SequenceNumber] = (mr.GetString(pr.Name), pr.Attributes);
                    }
                }

                var extractedParams = new List<ExtractedParam>();
                for (int idx = 0; idx < sig.ParameterTypes.Length; idx++)
                {
                    string pt = sig.ParameterTypes[idx];
                    paramNames.TryGetValue(idx + 1, out var info);
                    string pn = string.IsNullOrEmpty(info.Name) ? $"arg{idx}" : info.Name;
                    bool isOut = (info.Attrs & ParameterAttributes.Out) != 0 && pt.EndsWith("&", StringComparison.Ordinal);
                    bool isRef = !isOut && pt.EndsWith("&", StringComparison.Ordinal);
                    if (pt.EndsWith("&", StringComparison.Ordinal)) pt = pt[..^1];
                    bool isOpt = (info.Attrs & ParameterAttributes.Optional) != 0;
                    extractedParams.Add(new ExtractedParam(pn, pt, isOut, isRef, isOpt));
                }

                XmlMemberDoc? mDoc = FindMethodXmlDoc(xmlDocs, fullName.Replace('+', '.'), mName, extractedParams.Count);
                var em = new ExtractedMethod(
                    mName,
                    sig.ReturnType,
                    extractedParams,
                    access,
                    (m.Attributes & MethodAttributes.Static) != 0,
                    (m.Attributes & MethodAttributes.Virtual) != 0,
                    (m.Attributes & MethodAttributes.Abstract) != 0,
                    mDoc?.Summary,
                    mDoc?.Returns,
                    mDoc?.Params);

                if (isCtor) constructors.Add(em);
                else methods.Add(em);
            }

            var publicFields = new List<ExtractedField>();
            var privateFields = new List<ExtractedField>();
            var enumValues = new List<string>();

            foreach (var fh in td.GetFields())
            {
                var f = mr.GetFieldDefinition(fh);
                string fName = mr.GetString(f.Name);
                if (fName.StartsWith("<", StringComparison.Ordinal) && fName.Contains("k__BackingField", StringComparison.Ordinal))
                    continue;

                if (kind == "enum")
                {
                    if (fName == "value__") continue;
                    string? constVal = ReadConstant(mr, f.GetDefaultValue());
                    enumValues.Add(constVal != null ? $"{fName} = {constVal}" : fName);
                    continue;
                }

                var accessMask = f.Attributes & FieldAttributes.FieldAccessMask;
                string access = accessMask switch
                {
                    FieldAttributes.Public => "public",
                    FieldAttributes.Family => "protected",
                    FieldAttributes.Assembly => "internal",
                    _ => "private",
                };

                string fType = f.DecodeSignature(sigProvider, genericParams);
                bool isStatic = (f.Attributes & FieldAttributes.Static) != 0;
                bool isReadOnly = (f.Attributes & FieldAttributes.InitOnly) != 0 || (f.Attributes & FieldAttributes.Literal) != 0;
                string? constValStr = (f.Attributes & FieldAttributes.Literal) != 0 ? ReadConstant(mr, f.GetDefaultValue()) : null;
                var ef = new ExtractedField(fName, fType, access, isStatic, isReadOnly, constValStr);

                if (access == "public")
                {
                    publicFields.Add(ef);
                }
                else if (fName.StartsWith("_", StringComparison.Ordinal) && !fName.StartsWith("__", StringComparison.Ordinal))
                {
                    privateFields.Add(ef);
                }
            }

            return new ExtractedType(
                fullName,
                ns,
                name,
                kind,
                asmName,
                string.IsNullOrEmpty(baseType) || baseType == "System.Object" || baseType == "System.ValueType" || baseType == "System.Enum" ? null : baseType,
                interfaces,
                genericParams,
                typeDoc?.Summary,
                typeDoc?.Remarks,
                constructors,
                properties.OrderBy(p => p.Name, StringComparer.Ordinal).ToList(),
                events.OrderBy(e => e.Name, StringComparer.Ordinal).ToList(),
                methods.OrderBy(m => m.Access == "public" ? 0 : 1).ThenBy(m => m.Name, StringComparer.Ordinal).ToList(),
                publicFields.OrderBy(f => f.Name, StringComparer.Ordinal).ToList(),
                privateFields.OrderBy(f => f.Name, StringComparer.Ordinal).ToList(),
                enumValues);
        }

        return null;
    }

    private static XmlMemberDoc? FindMethodXmlDoc(Dictionary<string, XmlMemberDoc> xmlDocs, string typeFull, string methodName, int paramCount)
    {
        string prefix = $"M:{typeFull}.{methodName}";
        if (paramCount == 0 && xmlDocs.TryGetValue(prefix, out var exact)) return exact;
        foreach (var (k, v) in xmlDocs)
        {
            if (k.StartsWith(prefix + "(", StringComparison.Ordinal))
            {
                int commas = k[(prefix.Length + 1)..].Count(c => c == ',');
                if (commas + 1 == paramCount) return v;
            }
        }
        return null;
    }

    private static string? ReadConstant(MetadataReader mr, ConstantHandle ch)
    {
        if (ch.IsNil) return null;
        var c = mr.GetConstant(ch);
        var br = mr.GetBlobReader(c.Value);
        return c.TypeCode switch
        {
            ConstantTypeCode.Boolean => br.ReadBoolean().ToString().ToLowerInvariant(),
            ConstantTypeCode.SByte => br.ReadSByte().ToString(),
            ConstantTypeCode.Byte => br.ReadByte().ToString(),
            ConstantTypeCode.Int16 => br.ReadInt16().ToString(),
            ConstantTypeCode.UInt16 => br.ReadUInt16().ToString(),
            ConstantTypeCode.Int32 => br.ReadInt32().ToString(),
            ConstantTypeCode.UInt32 => br.ReadUInt32().ToString(),
            ConstantTypeCode.Int64 => br.ReadInt64().ToString(),
            ConstantTypeCode.UInt64 => br.ReadUInt64().ToString(),
            ConstantTypeCode.Single => br.ReadSingle().ToString("G"),
            ConstantTypeCode.Double => br.ReadDouble().ToString("G"),
            ConstantTypeCode.String => $"\"{br.ReadUTF16(br.Length)}\"",
            ConstantTypeCode.NullReference => "null",
            _ => null,
        };
    }

    private static string GetTypeDefFullName(MetadataReader mr, TypeDefinition td)
    {
        string name = mr.GetString(td.Name);
        if (td.IsNested)
        {
            var decl = mr.GetTypeDefinition(td.GetDeclaringType());
            return GetTypeDefFullName(mr, decl) + "+" + name;
        }
        string ns = mr.GetString(td.Namespace);
        return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
    }

    private static string ResolveEntityName(MetadataReader mr, EntityHandle handle)
    {
        if (handle.IsNil) return "";
        return handle.Kind switch
        {
            HandleKind.TypeDefinition => GetTypeDefFullName(mr, mr.GetTypeDefinition((TypeDefinitionHandle)handle)),
            HandleKind.TypeReference => ResolveTypeRef(mr, (TypeReferenceHandle)handle),
            HandleKind.TypeSpecification => mr.GetTypeSpecification((TypeSpecificationHandle)handle)
                .DecodeSignature(new FriendlySignatureProvider(), new List<string>()),
            _ => "",
        };
    }

    private static string ResolveTypeRef(MetadataReader mr, TypeReferenceHandle trh)
    {
        var tr = mr.GetTypeReference(trh);
        string name = mr.GetString(tr.Name);
        string ns = mr.GetString(tr.Namespace);
        if (tr.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            return ResolveTypeRef(mr, (TypeReferenceHandle)tr.ResolutionScope) + "+" + name;
        }
        return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
    }

    private static (List<BsmlTagExtracted> Tags, List<BsmlHandlerProp> Handlers) ExtractBsmlInventory(
        string bsmlDllPath,
        Dictionary<string, XmlMemberDoc> xmlDocs)
    {
        var tags = new List<BsmlTagExtracted>();
        var handlers = new List<BsmlHandlerProp>();

        using var fs = File.OpenRead(bsmlDllPath);
        using var pe = new PEReader(fs);
        if (!pe.HasMetadata) return (tags, handlers);
        var mr = pe.GetMetadataReader();

        foreach (var th in mr.TypeDefinitions)
        {
            var td = mr.GetTypeDefinition(th);
            string ns = mr.GetString(td.Namespace);
            string name = mr.GetString(td.Name);
            if ((td.Attributes & TypeAttributes.Abstract) != 0) continue;

            if (ns.StartsWith("BeatSaberMarkupLanguage.Tags", StringComparison.Ordinal) &&
                name.EndsWith("Tag", StringComparison.Ordinal))
            {
                var aliases = ExtractStringLiteralsFromMethod(pe, mr, td, "get_Aliases");
                string fullName = $"{ns}.{name}";
                xmlDocs.TryGetValue($"T:{fullName}", out var doc);
                if (aliases.Count > 0)
                {
                    tags.Add(new BsmlTagExtracted(name, aliases, doc?.Summary));
                }
            }
            else if (ns.StartsWith("BeatSaberMarkupLanguage.TypeHandlers", StringComparison.Ordinal) &&
                     name.EndsWith("Handler", StringComparison.Ordinal))
            {
                string targetComp = name.Replace("Handler", "", StringComparison.Ordinal);
                var propAliases = ExtractHandlerPropsFromMethod(pe, mr, td);
                foreach (var (propName, aliasList) in propAliases)
                {
                    handlers.Add(new BsmlHandlerProp(name, targetComp, propName, aliasList));
                }
            }
        }

        tags.Sort((a, b) => string.Compare(a.Aliases[0], b.Aliases[0], StringComparison.Ordinal));
        return (tags, handlers);
    }

    private static List<string> ExtractStringLiteralsFromMethod(PEReader pe, MetadataReader mr, TypeDefinition td, string methodName)
    {
        var result = new List<string>();
        foreach (var mh in td.GetMethods())
        {
            var m = mr.GetMethodDefinition(mh);
            if (mr.GetString(m.Name) != methodName || m.RelativeVirtualAddress == 0) continue;
            var body = pe.GetMethodBody(m.RelativeVirtualAddress);
            byte[] il = body.GetILBytes() ?? [];
            for (int i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] == 0x72) // ldstr
                {
                    int token = BitConverter.ToInt32(il, i + 1);
                    if ((token & 0xFF000000) == 0x70000000)
                    {
                        var ush = System.Reflection.Metadata.Ecma335.MetadataTokens.UserStringHandle(token & 0x00FFFFFF);
                        string s = mr.GetUserString(ush);
                        if (!string.IsNullOrWhiteSpace(s) && !result.Contains(s))
                        {
                            result.Add(s);
                        }
                    }
                    i += 4;
                }
            }
        }
        return result;
    }

    private static List<(string PropName, List<string> Aliases)> ExtractHandlerPropsFromMethod(
        PEReader pe, MetadataReader mr, TypeDefinition td)
    {
        var result = new List<(string, List<string>)>();
        foreach (var mh in td.GetMethods())
        {
            var m = mr.GetMethodDefinition(mh);
            if (mr.GetString(m.Name) != "get_Props" || m.RelativeVirtualAddress == 0) continue;
            var body = pe.GetMethodBody(m.RelativeVirtualAddress);
            byte[] il = body.GetILBytes() ?? [];
            // In BSML TypeHandler.Props: dictionary initializer pushes key ldstr, then string[] elements ldstr, then Add(key, array)
            var currentStrings = new List<string>();
            for (int i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] == 0x72) // ldstr
                {
                    int token = BitConverter.ToInt32(il, i + 1);
                    if ((token & 0xFF000000) == 0x70000000)
                    {
                        var ush = System.Reflection.Metadata.Ecma335.MetadataTokens.UserStringHandle(token & 0x00FFFFFF);
                        currentStrings.Add(mr.GetUserString(ush));
                    }
                    i += 4;
                }
                else if (il[i] == 0x6F || il[i] == 0x28) // callvirt / call (Dictionary.Add)
                {
                    int token = BitConverter.ToInt32(il, i + 1);
                    var eh = System.Reflection.Metadata.Ecma335.MetadataTokens.EntityHandle(token);
                    string callName = eh.Kind switch
                    {
                        HandleKind.MemberReference => mr.GetString(mr.GetMemberReference((MemberReferenceHandle)eh).Name),
                        HandleKind.MethodDefinition => mr.GetString(mr.GetMethodDefinition((MethodDefinitionHandle)eh).Name),
                        _ => "",
                    };
                    if (callName == "Add" && currentStrings.Count >= 2)
                    {
                        result.Add((currentStrings[0], currentStrings.Skip(1).Distinct().ToList()));
                        currentStrings.Clear();
                    }
                    i += 4;
                }
            }
        }
        return result;
    }

    private static void WriteBsmlTagsMdx(
        string mdxPath,
        List<BsmlTagExtracted> tags,
        List<BsmlHandlerProp> handlers)
    {
        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine("title: Complete BSML Tags & Attributes Reference");
        sb.AppendLine("description: Auto-extracted reference of every BSML 1.40.8 XML tag, alias, and component attribute handler for PC & Quest.");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("import { Aside } from '@astrojs/starlight/components';");
        sb.AppendLine();
        sb.AppendLine("<span class=\"badge-pc\">PC BSML 1.40.8</span> <span class=\"badge-quest\">Quest-BSML</span> <span class=\"badge-ver\">Auto-Extracted</span>");
        sb.AppendLine();
        sb.AppendLine("This page is automatically extracted from Beat Saber `1.40.8` `BSML.dll` (`BSMLTag` and `TypeHandler` metadata) so every tag alias and attribute name is verified against the actual runtime parser.");
        sb.AppendLine();
        sb.AppendLine("<Aside type=\"tip\" title=\"Quest-BSML Compatibility Note\">");
        sb.AppendLine("Quest-BSML implements almost all core layout, text, button, modal, and setting tags with the same XML names, **except** a few attributes differ slightly:");
        sb.AppendLine("- Use `background-color='#000000'` + `background-alpha='0.75'` on Quest-BSML (PC uses `bg-color='#000000BB'`).");
        sb.AppendLine("- For dynamic lists or complex settings panels on Quest, `BSML::Lite` (`CreateToggle`, `CreateSliderSetting`, `CreateDropdown`, `CreateStringSetting`) inside a `RectMask2D` scroll container is often cleaner and more reliable than custom XML bindings.");
        sb.AppendLine("</Aside>");
        sb.AppendLine();
        sb.AppendLine($"## All BSML XML Tags ({tags.Count} Tags)");
        sb.AppendLine();
        sb.AppendLine("| Primary Tag | Aliases | Handler Class |");
        sb.AppendLine("| --- | --- | --- |");
        foreach (var t in tags)
        {
            string primary = $"`<{t.Aliases[0]}>`";
            string rest = t.Aliases.Count > 1
                ? string.Join(", ", t.Aliases.Skip(1).Select(a => $"`<{a}>`"))
                : "—";
            sb.AppendLine($"| {primary} | {rest} | `{t.ClassName}` |");
        }

        sb.AppendLine();
        sb.AppendLine("## Component Attribute Handlers");
        sb.AppendLine();
        sb.AppendLine("Every XML attribute in BSML is processed by a `TypeHandler` attached to one of the Unity/HMUI/BSML components on that element:");
        sb.AppendLine();

        foreach (var group in handlers.GroupBy(h => h.HandlerClass).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            sb.AppendLine($"### `{group.Key}`");
            sb.AppendLine();
            sb.AppendLine("| Property Key | XML Attributes |");
            sb.AppendLine("| --- | --- |");
            foreach (var h in group.OrderBy(x => x.PropName, StringComparer.Ordinal))
            {
                string attrs = string.Join(", ", h.Aliases.Select(a => $"`{a}`"));
                sb.AppendLine($"| `{h.PropName}` | {attrs} |");
            }
            sb.AppendLine();
        }

        File.WriteAllText(mdxPath, sb.ToString());
    }

    private static string RenderTypeMdx(TargetSpec spec, ExtractedType t, QuestHeaderInfo? quest)
    {
        var sb = new StringBuilder();
        string displayName = t.ShortName.Contains('`') ? t.ShortName[..t.ShortName.IndexOf('`')] : t.ShortName;
        if (t.GenericParams.Count > 0)
        {
            displayName += $"<{string.Join(", ", t.GenericParams)}>";
        }

        sb.AppendLine("---");
        sb.AppendLine($"title: \"{EscapeYaml(displayName)}\"");
        sb.AppendLine($"description: \"{EscapeYaml($"Verified 1.40.8 API reference for {t.FullName} ({t.AssemblyName}.dll)" + (quest != null ? $" and Quest bs-cordl ({quest.IncludePath})" : ""))}\"");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("import { Aside, Tabs, TabItem } from '@astrojs/starlight/components';");
        sb.AppendLine();

        sb.Append("<span class=\"badge-pc\">PC C#</span> ");
        if (quest != null || spec.QuestEquivalent != null)
        {
            sb.Append("<span class=\"badge-quest\">Quest C++</span> ");
        }
        sb.AppendLine("<span class=\"badge-ver\">Verified 1.40.8</span>");
        sb.AppendLine();

        sb.AppendLine("<div class=\"api-meta-grid\">");
        sb.AppendLine($"  <div><strong>Full Name</strong><code>{EscapeHtml(t.FullName)}</code></div>");
        sb.AppendLine($"  <div><strong>Kind</strong><code>{t.Kind}</code></div>");
        sb.AppendLine($"  <div><strong>PC Assembly</strong><code>{t.AssemblyName}.dll</code></div>");
        if (t.BaseType != null)
        {
            sb.AppendLine($"  <div><strong>Inherits</strong><code>{EscapeHtml(t.BaseType)}</code></div>");
        }
        if (quest != null)
        {
            sb.AppendLine($"  <div><strong>Quest Header</strong><code>#include \"{EscapeHtml(quest.IncludePath)}\"</code></div>");
            sb.AppendLine($"  <div><strong>Quest C++ Type</strong><code>{EscapeHtml(quest.CppTypeName)}</code></div>");
        }
        sb.AppendLine("</div>");
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(t.SummaryDoc))
        {
            sb.AppendLine(EscapeMdxText(t.SummaryDoc));
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(spec.ModdingNote))
        {
            sb.AppendLine("<Aside type=\"note\" title=\"Modding Notes (1.40.8)\">");
            sb.AppendLine(spec.ModdingNote);
            sb.AppendLine("</Aside>");
            sb.AppendLine();
        }

        if (!string.IsNullOrWhiteSpace(spec.QuestEquivalent))
        {
            sb.AppendLine("<Aside type=\"tip\" title=\"Quest Equivalent\">");
            sb.AppendLine(spec.QuestEquivalent);
            sb.AppendLine("</Aside>");
            sb.AppendLine();
        }

        if (t.Interfaces.Count > 0)
        {
            sb.AppendLine("**Implements:** " + string.Join(", ", t.Interfaces.Select(i => $"`{i}`")));
            sb.AppendLine();
        }

        if (t.EnumValues.Count > 0)
        {
            sb.AppendLine("## Enum Values");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            foreach (string v in t.EnumValues) sb.AppendLine(v + ",");
            sb.AppendLine("```");
            sb.AppendLine();
        }

        if (t.Events.Count > 0)
        {
            sb.AppendLine("## Events");
            sb.AppendLine();
            sb.AppendLine("| Event | Delegate Type | Notes |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var e in t.Events)
            {
                string prefix = e.IsStatic ? "`static` " : "";
                sb.AppendLine($"| `{e.Name}` | {prefix}`{EscapeCodePipe(e.Type)}` | {EscapePipe(e.Doc ?? "")} |");
            }
            sb.AppendLine();
        }

        if (t.Properties.Count > 0)
        {
            sb.AppendLine("## Properties");
            sb.AppendLine();
            sb.AppendLine("| Property | Type | Access | Notes |");
            sb.AppendLine("| --- | --- | --- | --- |");
            foreach (var p in t.Properties)
            {
                string acc = (p.HasGetter, p.HasSetter) switch
                {
                    (true, true) => "get / set",
                    (true, false) => "get",
                    (false, true) => "set",
                    _ => "—",
                };
                string st = p.IsStatic ? "`static` " : "";
                sb.AppendLine($"| `{p.Name}` | {st}`{EscapeCodePipe(p.Type)}` | {acc} | {EscapePipe(p.Doc ?? "")} |");
            }
            sb.AppendLine();
        }

        if (t.Constructors.Count > 0)
        {
            sb.AppendLine("## Constructors");
            sb.AppendLine();
            sb.AppendLine("```csharp");
            foreach (var c in t.Constructors)
            {
                sb.AppendLine($"{c.Access} {displayName}({FormatParams(c.Params)});");
            }
            sb.AppendLine("```");
            sb.AppendLine();
        }

        if (t.Methods.Count > 0)
        {
            sb.AppendLine("## Methods");
            sb.AppendLine();
            sb.AppendLine("| Signature | Modifiers | Notes |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var m in t.Methods)
            {
                string sig = $"`{EscapeCodePipe(m.ReturnType)} {m.Name}({EscapeCodePipe(FormatParams(m.Params))})`";
                var mods = new List<string> { m.Access };
                if (m.IsStatic) mods.Add("static");
                if (m.IsAbstract) mods.Add("abstract");
                else if (m.IsVirtual) mods.Add("virtual");
                sb.AppendLine($"| {sig} | `{string.Join(" ", mods)}` | {EscapePipe(m.Doc ?? "")} |");
            }
            sb.AppendLine();
        }

        if (t.PublicFields.Count > 0)
        {
            sb.AppendLine("## Public Fields");
            sb.AppendLine();
            sb.AppendLine("| Field | Type | Modifiers |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var f in t.PublicFields)
            {
                var mods = new List<string>();
                if (f.IsStatic) mods.Add("static");
                if (f.IsReadOnly) mods.Add(f.ConstantValue != null ? $"const = {f.ConstantValue}" : "readonly");
                sb.AppendLine($"| `{f.Name}` | `{EscapeCodePipe(f.Type)}` | `{(mods.Count > 0 ? string.Join(" ", mods) : "field")}` |");
            }
            sb.AppendLine();
        }

        if (t.NotablePrivateFields.Count > 0)
        {
            sb.AppendLine("## Serialized / Internal Fields (Hook & FieldAccessor Targets)");
            sb.AppendLine();
            sb.AppendLine("Useful with SiraUtil/IPA `FieldAccessor<T, TField>` on PC or direct field access in Quest `bs-cordl`:");
            sb.AppendLine();
            sb.AppendLine("| Field | Type | Access |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var f in t.NotablePrivateFields.Take(40))
            {
                sb.AppendLine($"| `{f.Name}` | `{EscapeCodePipe(f.Type)}` | `{f.Access}` |");
            }
            sb.AppendLine();
        }

        if (quest != null)
        {
            sb.AppendLine("## Quest C++ (`bs-cordl`) Reference");
            sb.AppendLine();
            sb.AppendLine("```cpp");
            sb.AppendLine($"#include \"{quest.IncludePath}\"");
            if (t.Kind == "class")
            {
                string? hookMethod = t.Methods.FirstOrDefault(m => m.Name is "Start" or "Awake" or "DidActivate" or "Update")?.Name
                    ?? t.Methods.FirstOrDefault(m => !m.IsAbstract && !m.IsStatic)?.Name;
                if (hookMethod != null)
                {
                    sb.AppendLine();
                    sb.AppendLine($"// Example Scotland2 / beatsaber-hook pattern:");
                    sb.AppendLine($"// MAKE_HOOK_MATCH(Hook_{t.ShortName}_{hookMethod}, &{quest.CppTypeName}::{hookMethod}, ...)");
                }
            }
            sb.AppendLine("```");
            sb.AppendLine();

            if (quest.FieldOffsets.Count > 0)
            {
                sb.AppendLine("<details>");
                sb.AppendLine("<summary>IL2CPP Field Offsets (Quest 1.40.8 ARM64)</summary>");
                sb.AppendLine();
                sb.AppendLine("| Field | Offset |");
                sb.AppendLine("| --- | --- |");
                foreach (var (fn, off) in quest.FieldOffsets)
                {
                    sb.AppendLine($"| `{fn}` | `{off}` |");
                }
                sb.AppendLine();
                sb.AppendLine("</details>");
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    private static string RenderApiIndex(Dictionary<string, List<(TargetSpec Spec, ExtractedType Type, QuestHeaderInfo? Quest)>> byCategory)
    {
        int total = byCategory.Values.Sum(v => v.Count);
        var sb = new StringBuilder();
        sb.AppendLine("---");
        sb.AppendLine("title: API Reference Index (Beat Saber 1.40.8)");
        sb.AppendLine("description: Curated, auto-extracted PC C# and Quest C++ (bs-cordl) API documentation for Beat Saber 1.40.8, BSML, SiraUtil, and SongCore.");
        sb.AppendLine("---");
        sb.AppendLine();
        sb.AppendLine("import { Aside } from '@astrojs/starlight/components';");
        sb.AppendLine();
        sb.AppendLine($"This reference documents **{total} curated, modding-critical classes, interfaces, structs, and enums** extracted directly from **Beat Saber 1.40.8** managed assemblies and cross-referenced with Quest **`bs-cordl`** headers.");
        sb.AppendLine();
        sb.AppendLine("<Aside type=\"note\" title=\"Repeatable Metadata Extraction\">");
        sb.AppendLine("Every signature, property, event, field name, and IL2CPP offset in this section is generated automatically by `tools/ApiExtractor` using .NET `System.Reflection.Metadata` (zero hand-typed drift, zero decompiled game bodies). Use the search bar (`Ctrl+K`) to jump directly to any class, method, or field name.");
        sb.AppendLine("</Aside>");
        sb.AppendLine();

        foreach (var (catDir, items) in byCategory)
        {
            string title = items[0].Spec.CategoryTitle;
            sb.AppendLine($"## {title} ({items.Count})");
            sb.AppendLine();
            sb.AppendLine("<div class=\"api-index-table\">");
            sb.AppendLine();
            sb.AppendLine("| Type | Assembly | Platforms | Highlights |");
            sb.AppendLine("| --- | --- | --- | --- |");
            foreach (var (spec, t, quest) in items.OrderBy(x => x.Type.ShortName, StringComparer.Ordinal))
            {
                string slug = ToSlug(t.FullName);
                string platformBadge = quest != null
                    ? "<span class=\"badge-pc\">PC</span><span class=\"badge-quest\">Quest</span>"
                    : spec.QuestEquivalent != null
                        ? "<span class=\"badge-pc\">PC</span><span class=\"badge-quest\">Quest*</span>"
                        : "<span class=\"badge-pc\">PC</span>";
                string note = TruncateMarkdownSafe(spec.ModdingNote ?? t.SummaryDoc ?? "", 165);
                sb.AppendLine($"| [`{t.ShortName}`](./{catDir}/{slug}/) | `{t.AssemblyName}` | {platformBadge} | {EscapePipe(note)} |");
            }
            sb.AppendLine();
            sb.AppendLine("</div>");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string FormatParams(List<ExtractedParam> ps) =>
        string.Join(", ", ps.Select(p =>
            $"{(p.IsOut ? "out " : p.IsRef ? "ref " : "")}{p.Type} {p.Name}{(p.IsOptional ? " = default" : "")}"));

    private static string ToSlug(string fullName) =>
        Regex.Replace(fullName.ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');

    private static string EscapeYaml(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string EscapeHtml(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string TruncateMarkdownSafe(string text, int maxLen)
    {
        if (text.Length <= maxLen) return text;
        string cut = text[..maxLen];
        int lastSpace = cut.LastIndexOf(' ');
        if (lastSpace > maxLen / 2) cut = cut[..lastSpace];

        // If truncation landed inside an inline `code` span or **bold** span, trim back before its opener.
        if (cut.Count(c => c == '`') % 2 == 1)
        {
            int lastTick = cut.LastIndexOf('`');
            if (lastTick > 0) cut = cut[..lastTick];
        }
        int boldCount = 0;
        for (int i = 0; i + 1 < cut.Length; i++)
        {
            if (cut[i] == '*' && cut[i + 1] == '*') { boldCount++; i++; }
        }
        if (boldCount % 2 == 1)
        {
            int lastBold = cut.LastIndexOf("**", StringComparison.Ordinal);
            if (lastBold > 0) cut = cut[..lastBold];
        }

        return cut.TrimEnd(' ', ',', ';', ':', '-', '(', '[') + "…";
    }

    private static string EscapeMdxText(string s)
    {
        // Escape MDX-special chars outside inline backtick code spans
        var parts = s.Split('`');
        for (int i = 0; i < parts.Length; i += 2)
        {
            parts[i] = parts[i].Replace("<", "&lt;").Replace(">", "&gt;").Replace("{", "\\{").Replace("}", "\\}");
        }
        return string.Join("`", parts);
    }

    private static string EscapeCodePipe(string s) =>
        s.Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");

    private static string EscapePipe(string s) =>
        EscapeMdxText(s).Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");
}

internal sealed class FriendlySignatureProvider : ISignatureTypeProvider<string, List<string>>
{
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Void => "void",
        PrimitiveTypeCode.Boolean => "bool",
        PrimitiveTypeCode.Char => "char",
        PrimitiveTypeCode.SByte => "sbyte",
        PrimitiveTypeCode.Byte => "byte",
        PrimitiveTypeCode.Int16 => "short",
        PrimitiveTypeCode.UInt16 => "ushort",
        PrimitiveTypeCode.Int32 => "int",
        PrimitiveTypeCode.UInt32 => "uint",
        PrimitiveTypeCode.Int64 => "long",
        PrimitiveTypeCode.UInt64 => "ulong",
        PrimitiveTypeCode.Single => "float",
        PrimitiveTypeCode.Double => "double",
        PrimitiveTypeCode.String => "string",
        PrimitiveTypeCode.Object => "object",
        PrimitiveTypeCode.IntPtr => "IntPtr",
        PrimitiveTypeCode.UIntPtr => "UIntPtr",
        _ => typeCode.ToString(),
    };

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var td = reader.GetTypeDefinition(handle);
        string name = reader.GetString(td.Name);
        int tick = name.IndexOf('`');
        return tick >= 0 ? name[..tick] : name;
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var tr = reader.GetTypeReference(handle);
        string name = reader.GetString(tr.Name);
        int tick = name.IndexOf('`');
        return tick >= 0 ? name[..tick] : name;
    }

    public string GetSZArrayType(string elementType) => $"{elementType}[]";
    public string GetArrayType(string elementType, ArrayShape shape) => $"{elementType}[{new string(',', Math.Max(0, shape.Rank - 1))}]";
    public string GetByReferenceType(string elementType) => $"{elementType}&";
    public string GetPointerType(string elementType) => $"{elementType}*";
    public string GetPinnedType(string elementType) => elementType;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
    public string GetFunctionPointerType(MethodSignature<string> signature) => "fn*";

    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) =>
        genericType == "Nullable" && typeArguments.Length == 1
            ? $"{typeArguments[0]}?"
            : $"{genericType}<{string.Join(", ", typeArguments)}>";

    public string GetGenericTypeParameter(List<string> genericContext, int index) =>
        index >= 0 && index < genericContext.Count ? genericContext[index] : $"T{index}";

    public string GetGenericMethodParameter(List<string> genericContext, int index) => $"TM{index}";

    public string GetTypeFromSpecification(MetadataReader reader, List<string> genericContext, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
}
