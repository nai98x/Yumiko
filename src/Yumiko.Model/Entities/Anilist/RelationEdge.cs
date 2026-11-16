namespace Yumiko.Model.Entities.Anilist
{
    public class RelationEdge
    {
        /// <summary>AniList <c>MediaRelation</c> value (<c>SOURCE</c>, <c>ADAPTATION</c>, <c>SEQUEL</c>...).</summary>
        public string RelationType { get; set; } = null!;

        public RelationNode Node { get; set; } = null!;
    }
}
