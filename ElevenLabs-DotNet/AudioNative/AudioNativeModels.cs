// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace ElevenLabs.AudioNative
{
    public sealed class CreateAudioNativeProjectRequest
    {
        public CreateAudioNativeProjectRequest(string name)
        {
            Name = name;
        }

        public string Name { get; set; }

        public string Author { get; set; }

        public string Title { get; set; }

        public string TextColor { get; set; }

        public string BackgroundColor { get; set; }

        public string VoiceId { get; set; }

        public string ModelId { get; set; }

        public Stream File { get; set; }

        public string FileName { get; set; } = "content.html";

        public bool? AutoConvert { get; set; }

        public string ApplyTextNormalization { get; set; }

        public IReadOnlyList<PronunciationDictionaryLocator> PronunciationDictionaryLocators { get; set; }
    }

    public sealed class AudioNativeCreateProjectResponse
    {
        [JsonPropertyName("project_id")]
        public string ProjectId { get; set; }

        [JsonPropertyName("converting")]
        public bool Converting { get; set; }

        [JsonPropertyName("html_snippet")]
        public string HtmlSnippet { get; set; }
    }

    public sealed class AudioNativeUpdateContentFromUrlRequest
    {
        public AudioNativeUpdateContentFromUrlRequest(string url, string author = null, string title = null)
        {
            Url = url;
            Author = author;
            Title = title;
        }

        [JsonPropertyName("url")]
        public string Url { get; set; }

        [JsonPropertyName("author")]
        public string Author { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }
    }

    public sealed class AudioNativeUpdateProjectContentRequest
    {
        public Stream File { get; set; }

        public string FileName { get; set; } = "content.html";

        public bool? AutoConvert { get; set; }

        public bool? AutoPublish { get; set; }
    }

    public sealed class AudioNativeEditContentResponse
    {
        [JsonPropertyName("project_id")]
        public string ProjectId { get; set; }

        [JsonPropertyName("converting")]
        public bool Converting { get; set; }

        [JsonPropertyName("publishing")]
        public bool Publishing { get; set; }

        [JsonPropertyName("html_snippet")]
        public string HtmlSnippet { get; set; }
    }

    public sealed class AudioNativeProjectSettingsResponse
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        [JsonPropertyName("snapshot_id")]
        public string SnapshotId { get; set; }

        [JsonPropertyName("settings")]
        public AudioNativeProjectSettings Settings { get; set; }
    }

    public sealed class AudioNativeProjectSettings
    {
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("image")]
        public string Image { get; set; }

        [JsonPropertyName("author")]
        public string Author { get; set; }

        [JsonPropertyName("small")]
        public bool Small { get; set; }

        [JsonPropertyName("text_color")]
        public string TextColor { get; set; }

        [JsonPropertyName("background_color")]
        public string BackgroundColor { get; set; }

        [JsonPropertyName("sessionization")]
        public int Sessionization { get; set; }

        [JsonPropertyName("audio_path")]
        public string AudioPath { get; set; }

        [JsonPropertyName("audio_url")]
        public string AudioUrl { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }
    }
}
