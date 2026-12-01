namespace Yumiko.Model.Entities.Anilist;

public class AiringSchedule
{
    /// <summary>Unix time, in seconds.</summary>
    public long AiringAt { get; set; }

    public int Episode { get; set; }

    /// <summary>Missing when the schedule is nested inside its own media (<c>nextAiringEpisode</c>).</summary>
    public Media? Media { get; set; }
}
