// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// A single segment in a project's source transcript.
    /// </summary>
    public sealed class DubbingTranscriptSegment
    {
        /// <summary>
        /// Stable identifier of the segment, used to address it in edit requests.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        /// <summary>
        /// The transcribed text of the segment.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("text")]
        public string Text { get; private set; }

        /// <summary>
        /// Identifier of the segment's speaker.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("speaker_id")]
        public string SpeakerId { get; private set; }

        /// <summary>
        /// Start time of the segment, in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("start_s")]
        public double StartSeconds { get; private set; }

        /// <summary>
        /// End time of the segment, in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("end_s")]
        public double EndSeconds { get; private set; }

        /// <summary>
        /// Caller-supplied external ID for this segment, if provided.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("external_id")]
        public string ExternalId { get; private set; }
    }

    /// <summary>
    /// A single segment in a language target's transcript.
    /// </summary>
    public sealed class DubbingTargetTranscriptSegment
    {
        /// <summary>
        /// Stable identifier of the segment (from the source).
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        /// <summary>
        /// Identifier of the segment's speaker.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("speaker_id")]
        public string SpeakerId { get; private set; }

        /// <summary>
        /// Start time of the segment, in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("start_s")]
        public double StartSeconds { get; private set; }

        /// <summary>
        /// End time of the segment, in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("end_s")]
        public double EndSeconds { get; private set; }

        /// <summary>
        /// The source-language text of the segment.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("source_text")]
        public string SourceText { get; private set; }

        /// <summary>
        /// The translated text, or null if not translated yet (or marked for re-translation).
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("translation")]
        public string Translation { get; private set; }
    }

    /// <summary>
    /// Source transcript response for a dubbing project.
    /// </summary>
    public sealed class DubbingSourceTranscriptResponse
    {
        /// <summary>
        /// BCP-47 language tag of the source transcript, or null if unknown.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("language")]
        public string Language { get; private set; }

        /// <summary>
        /// Source segments in playback order.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("segments")]
        public IReadOnlyList<DubbingTranscriptSegment> Segments { get; private set; }

        /// <summary>
        /// Source transcript revision at read time.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Target transcript response for a dubbing language target.
    /// </summary>
    public sealed class DubbingTargetTranscriptResponse
    {
        /// <summary>
        /// BCP-47 language tag of the source transcript.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("source_language")]
        public string SourceLanguage { get; private set; }

        /// <summary>
        /// BCP-47 language tag this target is translated into.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("target_language")]
        public string TargetLanguage { get; private set; }

        /// <summary>
        /// Target segments in playback order.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("segments")]
        public IReadOnlyList<DubbingTargetTranscriptSegment> Segments { get; private set; }

        /// <summary>
        /// Target transcript revision at read time.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Request body to add a new segment to a project's source transcript.
    /// </summary>
    public sealed class DubbingSegmentCreateRequest
    {
        public DubbingSegmentCreateRequest(string text, string speakerId, double startSeconds, double endSeconds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(text);
            ArgumentException.ThrowIfNullOrWhiteSpace(speakerId);

            Text = text;
            SpeakerId = speakerId;
            StartSeconds = startSeconds;
            EndSeconds = endSeconds;
        }

        [JsonPropertyName("text")]
        public string Text { get; }

        [JsonPropertyName("speaker_id")]
        public string SpeakerId { get; }

        [JsonPropertyName("start_s")]
        public double StartSeconds { get; }

        [JsonPropertyName("end_s")]
        public double EndSeconds { get; }
    }

    /// <summary>
    /// Request body to partially update a source transcript segment.
    /// </summary>
    public sealed class DubbingSegmentUpdateRequest
    {
        public DubbingSegmentUpdateRequest(
            string text = null,
            string speakerId = null,
            double? startSeconds = null,
            double? endSeconds = null)
        {
            Text = text;
            SpeakerId = speakerId;
            StartSeconds = startSeconds;
            EndSeconds = endSeconds;
        }

        [JsonPropertyName("text")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Text { get; }

        [JsonPropertyName("speaker_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string SpeakerId { get; }

        [JsonPropertyName("start_s")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? StartSeconds { get; }

        [JsonPropertyName("end_s")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? EndSeconds { get; }
    }

    /// <summary>
    /// Request body to update multiple source transcript segments in a single request (1 to 500 segments).
    /// </summary>
    public sealed class DubbingBulkSegmentUpdateRequest
    {
        public DubbingBulkSegmentUpdateRequest(IReadOnlyDictionary<string, DubbingSegmentUpdateRequest> segments)
        {
            ArgumentNullException.ThrowIfNull(segments);

            if (segments.Count == 0)
            {
                throw new ArgumentException("At least one segment update must be provided.", nameof(segments));
            }

            Segments = segments;
        }

        [JsonPropertyName("segments")]
        public IReadOnlyDictionary<string, DubbingSegmentUpdateRequest> Segments { get; }
    }

    /// <summary>
    /// Request body to update a target transcript segment's translation.
    /// Pass <see langword="null"/> for <see cref="Translation"/> to mark the segment for re-translation.
    /// </summary>
    public sealed class DubbingTargetSegmentUpdateRequest
    {
        public DubbingTargetSegmentUpdateRequest(string translation)
        {
            Translation = translation;
        }

        [JsonPropertyName("translation")]
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public string Translation { get; }
    }

    /// <summary>
    /// Request body to update multiple target transcript segments in a single request (1 to 500 segments).
    /// </summary>
    public sealed class DubbingBulkTargetSegmentUpdateRequest
    {
        public DubbingBulkTargetSegmentUpdateRequest(IReadOnlyDictionary<string, DubbingTargetSegmentUpdateRequest> segments)
        {
            ArgumentNullException.ThrowIfNull(segments);

            if (segments.Count == 0)
            {
                throw new ArgumentException("At least one target segment update must be provided.", nameof(segments));
            }

            Segments = segments;
        }

        [JsonPropertyName("segments")]
        public IReadOnlyDictionary<string, DubbingTargetSegmentUpdateRequest> Segments { get; }
    }

    /// <summary>
    /// Response returned after adding or updating a single source transcript segment.
    /// </summary>
    public sealed class DubbingSourceSegmentUpdateResponse
    {
        [JsonInclude]
        [JsonPropertyName("segment")]
        public DubbingTranscriptSegment Segment { get; private set; }

        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Response returned after bulk-updating source transcript segments.
    /// </summary>
    public sealed class DubbingBulkSourceSegmentUpdateResponse
    {
        [JsonInclude]
        [JsonPropertyName("segments")]
        public IReadOnlyList<DubbingTranscriptSegment> Segments { get; private set; }

        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Response returned after updating a single target transcript segment.
    /// </summary>
    public sealed class DubbingTargetSegmentUpdateResponse
    {
        [JsonInclude]
        [JsonPropertyName("segment")]
        public DubbingTargetTranscriptSegment Segment { get; private set; }

        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Response returned after bulk-updating target transcript segments.
    /// </summary>
    public sealed class DubbingBulkTargetSegmentUpdateResponse
    {
        [JsonInclude]
        [JsonPropertyName("segments")]
        public IReadOnlyList<DubbingTargetTranscriptSegment> Segments { get; private set; }

        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }

    /// <summary>
    /// Response returned after deleting a source transcript segment.
    /// </summary>
    public sealed class DubbingTranscriptRevisionResponse
    {
        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }
    }
}
