using Newtonsoft.Json;

namespace SSF2ModManager.Models
{
    public sealed class ArchiveModIndex
    {
        [JsonProperty("version")]
        public int Version { get; set; }

        [JsonProperty("updated")]
        public string? Updated { get; set; }

        [JsonProperty("entries")]
        public List<ArchiveModEntry> Entries { get; set; } = new();
    }

    public sealed class ArchiveModEntry
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("name")]
        public string Name { get; set; } = "";

        [JsonProperty("creator")]
        public string Creator { get; set; } = "";

        [JsonProperty("modType")]
        public string ModType { get; set; } = "";

        [JsonProperty("summary")]
        public string Summary { get; set; } = "";

        [JsonProperty("downloadUrl")]
        public string DownloadUrl { get; set; } = "";

        [JsonProperty("host")]
        public string Host { get; set; } = "";

        [JsonProperty("youtubeId")]
        public string YoutubeId { get; set; } = "";

        [JsonProperty("youtubeUrl")]
        public string YoutubeUrl { get; set; } = "";

        [JsonProperty("uploaded")]
        public string Uploaded { get; set; } = "";

        [JsonProperty("permission")]
        public string Permission { get; set; } = "";

        [JsonProperty("onGameBanana")]
        public string OnGameBanana { get; set; } = "";

        /// <summary>YouTube card thumbnail (characters and stages). Falls back to entry id when youtubeId is blank.</summary>
        public string PreviewUrl
        {
            get
            {
                var id = !string.IsNullOrWhiteSpace(YoutubeId) ? YoutubeId.Trim()
                    : !string.IsNullOrWhiteSpace(Id) ? Id.Trim()
                    : "";
                return string.IsNullOrWhiteSpace(id)
                    ? ""
                    : "https://img.youtube.com/vi/" + id + "/hqdefault.jpg";
            }
        }
    }
}
