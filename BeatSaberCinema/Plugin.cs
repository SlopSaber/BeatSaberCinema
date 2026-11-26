using System.IO;
using BeatSaberMarkupLanguage;
using BS_Utils.Utilities;
using IPA;
using IPA.Config.Stores;
using Logger = IPA.Logging.Logger;
using IPA.Utilities;
using JetBrains.Annotations;
using SongCore;
using UnityEngine.SceneManagement;
using Zenject;
using Config = IPA.Config.Config;

namespace BeatSaberCinema
{
	[Plugin(RuntimeOptions.DynamicInit)]
	[UsedImplicitly]
	public class Plugin
	{
		private static string MenuSceneName =>
#if LEGATO_BEFORE_MULTIPLAYER
			"MainMenu";
#else
			BS_Utils.SceneNames.Menu;
#endif
		internal const string CAPABILITY = "Cinema";
		private HarmonyPatchController? _harmonyPatchController;
		private static bool _enabled;
		private static bool _filterAdded;
		internal static bool IsEnabled => _enabled;

		internal static DiContainer menuContainer = null!;
		internal static DiContainer gameCoreContainer = null!;

		public static bool Enabled
		{
			get => _enabled && SettingsStore.Instance.PluginEnabled;
			private set => _enabled = value;
		}

		[Init]
		[UsedImplicitly]
		public void Init(Logger ipaLogger, Config config)
		{
			Log.IpaLogger = ipaLogger;
			SettingsStore.Instance = config.Generated<SettingsStore>();
			Log.Debug("Plugin initialized");
		}

		[OnStart]
		[UsedImplicitly]
		public void OnApplicationStart()
		{
			Log.Debug("Hardware info:\n"+Util.GetHardwareInfo(), true);
			BSEvents.OnLoad();
			VideoLoader.Init();
		}

		private static void OnMenuSceneLoadedFresh(ScenesTransitionSetupData scenesTransition)
		{
			if (!_enabled) return;
			PlaybackController.Create();
			if (PlaybackController.Instance != null) PlaybackController.Instance.Resume();

			if (VideoMenu.Instance != null)
			{
				VideoMenu.RemoveTab();
			}
			VideoMenu.AddTab();

			SettingsUI.CreateMenu();
			SongPreviewPlayerController.Init();
			AddBetterSongListFilter();
		}

		internal static void TryRestoreMenu()
		{
			if (!_enabled || VideoMenu.Instance != null || PlaybackController.Instance == null || !PlaybackController.Instance.IsInMenu ||
				SceneManager.GetActiveScene().name != MenuSceneName) return;
			var container = BeatSaberUI.DiContainer;
			if (container == null || container.IsInstalling) return;
			var menu = container.TryResolve<MainFlowCoordinator>();
			if (menu == null || !menu.gameObject.scene.IsValid() || !menu.gameObject.scene.isLoaded) return;
			menuContainer = container;
			OnMenuSceneLoadedFresh(null!);
			var detail = container.TryResolve<StandardLevelDetailViewController>();
			if (detail != null && detail.isActiveAndEnabled && detail.isActivated && detail.gameObject.scene.IsValid() && detail.gameObject.scene.isLoaded)
			{
#if LEGATO_BEFORE_MULTIPLAYER
				VideoMenu.Instance?.HandleDidSelectLevel(detail._previewBeatmapLevel);
#else
				VideoMenu.Instance?.HandleDidSelectLevel(detail.beatmapLevel);
#endif
			}
		}

		[OnEnable]
		[UsedImplicitly]
		public void OnEnable()
		{
			Enabled = true;
			ScreenShaderKeywords.Enable();
			BSEvents.lateMenuSceneLoadedFresh += OnMenuSceneLoadedFresh;
			_harmonyPatchController = new HarmonyPatchController();
			ApplyHarmonyPatches();
			EnvironmentController.Init();
			Collections.RegisterCapability(CAPABILITY);
			if (File.Exists(Path.Combine(UnityGame.InstallPath, "dxgi.dll")))
			{
				Log.Warn("dxgi.dll is present, video may fail to play. To fix this, delete the file dxgi.dll from your main Beat Saber folder (not in Plugins).");
			}

			//No need to index maps if the filter isn't going to be applied anyway
			if (InstalledMods.BetterSongList)
			{
				Loader.SongsLoadedEvent += VideoLoader.IndexMaps;
			}

			if (PlaybackController.Instance != null) PlaybackController.Instance.Resume();
			TryRestoreMenu();
		}

		[OnDisable]
		[UsedImplicitly]
		public void OnDisable()
		{
			Enabled = false;
			if (PlaybackController.Instance != null) PlaybackController.Instance.Suspend();
			ScreenShaderKeywords.Disable();
			BSEvents.lateMenuSceneLoadedFresh -= OnMenuSceneLoadedFresh;
			Loader.SongsLoadedEvent -= VideoLoader.IndexMaps;
			RemoveHarmonyPatches();
			_harmonyPatchController = null;
			SettingsUI.RemoveMenu();

			VideoMenu.RemoveTab();
			EnvironmentController.Disable();
			VideoLoader.StopFileSystemWatcher();
			Collections.DeregisterCapability(CAPABILITY);
		}

		private void ApplyHarmonyPatches()
		{
			_harmonyPatchController?.PatchAll();
		}

		private void RemoveHarmonyPatches()
		{
			_harmonyPatchController?.UnpatchAll();
		}

		private static void AddBetterSongListFilter()
		{
			if (!InstalledMods.BetterSongList || _filterAdded)
			{
				return;
			}

			_filterAdded = BetterSongList.FilterMethods.Register(new HasVideoFilter());

			if (_filterAdded)
			{
				Log.Debug($"Registered {nameof(HasVideoFilter)}");
			}
			else
			{
				Log.Error($"Failed to register {nameof(HasVideoFilter)}");
			}
		}
	}
}
