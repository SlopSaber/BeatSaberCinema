using System;
using HarmonyLib;
using JetBrains.Annotations;
using SongCore;

// ReSharper disable InconsistentNaming

namespace BeatSaberCinema.Patches
{
	[HarmonyAfter("com.kyle1413.BeatSaber.SongCore")]
	[HarmonyPatch]
	[UsedImplicitly]
	public class StandardLevelDetailViewRefreshContent
	{

		[UsedImplicitly]
		[HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() => Legato.UI.LevelDetailAccess.RefreshMethod;

        [HarmonyPostfix]
        private static void Postfix(object __instance)
		{
			var view = Legato.UI.LevelDetailAccess.CompletedView(__instance);
            if (view == null) return;
			try
			{
				if (PlaybackController.Instance?.VideoConfig == null)
				{
					return;
				}

				if (Legato.UI.LevelDetailAccess.Precalculated(Legato.UI.LevelDetailAccess.Level(view)))
				{
					return;
				}

				var songData = Collections.GetCustomLevelSongData(Legato.UI.LevelDetailAccess.Level(view).levelID);
				if (songData == null)
				{
					return;
				}

				var diffData = Collections.GetCustomLevelSongDifficultyData(Legato.UI.LevelDetailAccess.Key(view));
				Events.SetExtraSongData(songData, diffData);

				if (diffData?.HasCinemaRequirement() != true)
				{
					return;
				}

				if (PlaybackController.Instance.VideoConfig?.IsPlayable == true || PlaybackController.Instance.VideoConfig?.forceEnvironmentModifications == true)
				{
					Log.Debug("Requirement fulfilled");
					return;
				}

				Log.Info("Cinema requirement not met for "+Legato.UI.LevelDetailAccess.Level(view).songName);
#if LEGATO_BEFORE_MULTIPLAYER
				view._playButton.interactable = false;
#else
				view._actionButton.interactable = false;
#endif
				view._practiceButton.interactable = false;
			}
			catch (Exception e)
			{
				Log.Error(e);
			}
		}
	}
}
