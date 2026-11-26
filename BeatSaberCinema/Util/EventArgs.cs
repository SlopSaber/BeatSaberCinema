#if !LEGATO_BEFORE_MULTIPLAYER
using BeatmapEditor3D.DataModels;
#endif

namespace BeatSaberCinema
{
	public class LevelSelectedArgs
	{
		public readonly BeatmapLevel? BeatmapLevel;
#if !LEGATO_BEFORE_MULTIPLAYER
		public readonly BeatmapDataModel? BeatmapData;
#endif
		public readonly string? OriginalPath;

#if LEGATO_BEFORE_MULTIPLAYER
		public LevelSelectedArgs(BeatmapLevel? level, string? originalPath = null)
#else
		public LevelSelectedArgs(BeatmapLevel? level, BeatmapDataModel? beatmapData = null, string? originalPath = null)
#endif
		{
			BeatmapLevel = level;
#if !LEGATO_BEFORE_MULTIPLAYER
			BeatmapData = beatmapData;
#endif
			OriginalPath = originalPath;
		}
	}

	public class ExtraSongDataArgs
	{
		public readonly SongCore.Data.SongData? SongData;
		public readonly SongCore.Data.SongData.DifficultyData? SelectedDifficultyData;

		public ExtraSongDataArgs(SongCore.Data.SongData? songData, SongCore.Data.SongData.DifficultyData? selectedDifficultyData)
		{
			SongData = songData;
			SelectedDifficultyData = selectedDifficultyData;
		}
	}
}