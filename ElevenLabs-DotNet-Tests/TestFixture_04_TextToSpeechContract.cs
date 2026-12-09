// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using ElevenLabs.TextToSpeech;
using ElevenLabs.Voices;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Tests
{
    [TestFixture]
    internal class TestFixture_04_TextToSpeechContract
    {
        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> responder;

            public HttpRequestMessage LastRequest { get; private set; }

            public string LastRequestBody { get; private set; }

            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                this.responder = responder;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastRequest = request;
                LastRequestBody = request.Content != null
                    ? await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)
                    : null;
                return responder(request);
            }
        }

        private static ElevenLabsClient CreateMockClient(StubHttpMessageHandler handler)
        {
            var httpClient = new HttpClient(handler);
            var auth = new ElevenLabsAuthentication("test-api-key");
            return new ElevenLabsClient(auth, httpClient: httpClient);
        }

        private static HttpResponseMessage CreateAudioResponse(byte[] audioBytes = null, string historyItemId = "test-clip-id")
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(audioBytes ?? [1, 2, 3, 4])
            };
            response.Headers.Add("history-item-id", historyItemId);
            return response;
        }

        [Test]
        [TestCase(true, "enable_logging=false")]
        [TestCase(false, "enable_logging=true")]
        [TestCase(null, null)]
        public async Task Test_01_DisableRetention_QueryMapping(bool? disableRetention, string expectedQueryFragment)
        {
            var handler = new StubHttpMessageHandler(_ => CreateAudioResponse());
            using var client = CreateMockClient(handler);
            client.TextToSpeechEndpoint.DisableRetention = disableRetention;

            var request = new TextToSpeechRequest(
                Voice.Adam,
                "Hello world",
                voiceSettings: new VoiceSettings());

            var clip = await client.TextToSpeechEndpoint.TextToSpeechAsync(request);

            Assert.IsNotNull(clip);
            Assert.IsNotNull(handler.LastRequest);
            var query = handler.LastRequest.RequestUri?.Query ?? string.Empty;

            if (expectedQueryFragment == null)
            {
                Assert.That(query, Does.Not.Contain("enable_logging"));
            }
            else
            {
                Assert.That(query, Does.Contain(expectedQueryFragment));
            }
        }

        [Test]
        public async Task Test_02_StreamWithTimeStamps_AccumulatesNormalizedAlignment_AndHandlesNulls()
        {
            var chunk1Json = JsonSerializer.Serialize(new
            {
                audio_base64 = Convert.ToBase64String(new byte[] { 1, 2 }),
                alignment = new
                {
                    characters = new[] { "1", "0" },
                    character_start_times_seconds = new[] { 0.0, 0.1 },
                    character_end_times_seconds = new[] { 0.1, 0.2 }
                },
                normalized_alignment = new
                {
                    characters = new[] { "t", "e", "n" },
                    character_start_times_seconds = new[] { 0.0, 0.05, 0.1 },
                    character_end_times_seconds = new[] { 0.05, 0.1, 0.2 }
                }
            });

            var chunk2Json = JsonSerializer.Serialize(new
            {
                audio_base64 = Convert.ToBase64String(new byte[] { 3, 4 }),
                alignment = (object)null,
                normalized_alignment = (object)null
            });

            var ssePayload = $"{chunk1Json}\n{chunk2Json}\n";

            var handler = new StubHttpMessageHandler(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(ssePayload, Encoding.UTF8, "application/json")
                };
                response.Headers.Add("history-item-id", "ts-clip-id");
                return response;
            });

            using var client = CreateMockClient(handler);
            var partialClips = new List<VoiceClip>();
            var request = new TextToSpeechRequest(
                Voice.Adam,
                "10",
                voiceSettings: new VoiceSettings(),
                outputFormat: OutputFormat.PCM_32000,
                withTimestamps: true);

            var finalClip = await client.TextToSpeechEndpoint.TextToSpeechAsync(request, partialClip =>
            {
                partialClips.Add(partialClip);
                return Task.CompletedTask;
            });

            Assert.AreEqual(2, partialClips.Count);
            Assert.AreEqual(32000, finalClip.SampleRate);
            Assert.AreEqual(new byte[] { 1, 2, 3, 4 }, finalClip.ClipData.ToArray());

            // Chunk 1 has both alignment and normalized_alignment
            Assert.AreEqual(2, partialClips[0].TimestampedTranscriptCharacters.Length);
            Assert.AreEqual(3, partialClips[0].NormalizedTimestampedTranscriptCharacters.Length);
            Assert.AreEqual("t", partialClips[0].NormalizedTimestampedTranscriptCharacters[0].Character);
            Assert.AreEqual("e", partialClips[0].NormalizedTimestampedTranscriptCharacters[1].Character);
            Assert.AreEqual("n", partialClips[0].NormalizedTimestampedTranscriptCharacters[2].Character);

            // Chunk 2 has null alignments -> safely empty arrays
            Assert.IsNotNull(partialClips[1].TimestampedTranscriptCharacters);
            Assert.IsEmpty(partialClips[1].TimestampedTranscriptCharacters);
            Assert.IsNotNull(partialClips[1].NormalizedTimestampedTranscriptCharacters);
            Assert.IsEmpty(partialClips[1].NormalizedTimestampedTranscriptCharacters);

            // Final clip accumulates both alignments
            Assert.AreEqual(2, finalClip.TimestampedTranscriptCharacters.Length);
            Assert.AreEqual(3, finalClip.NormalizedTimestampedTranscriptCharacters.Length);
            Assert.AreEqual(new[] { "t", "e", "n" }, finalClip.NormalizedTimestampedTranscriptCharacters.Select(c => c.Character).ToArray());
        }

        [Test]
        public void Test_03_TextToSpeechRequest_Serialization_And_LocatorCap()
        {
            var locators = new List<PronunciationDictionaryLocator>
            {
                new("dict-1", "ver-1"),
                new("dict-2", "ver-2"),
                new("dict-3", "ver-3"),
                new("dict-4", "ver-4")
            };

            var audioEffects = new AudioEffectsSpec
            {
                FilterPresetId = "phone",
                Distance = 0.25f,
                EnvironmentId = "small_room",
                BackgroundNoiseId = "cafe",
                SendLevel = 0.6f,
                Pan = -0.5f
            };

            var request = new TextToSpeechRequest(
                voice: Voice.Adam,
                text: "Hello world",
                voiceSettings: new VoiceSettings(),
                seed: uint.MaxValue,
                pronunciationDictionaryLocators: locators,
                applyTextNormalization: TextNormalization.On,
                applyLanguageTextNormalization: true,
                usePvcAsIvc: true,
                audioEffects: audioEffects);

            // Original caller list must not be mutated
            Assert.AreEqual(4, locators.Count);
            Assert.AreEqual(3, request.PronunciationDictionaryLocators.Count);
            Assert.AreEqual(uint.MaxValue, request.Seed);
#pragma warning disable CS0618
            Assert.AreEqual(true, request.ApplyLanguageTextNormalization);
#pragma warning restore CS0618
            Assert.AreEqual(true, request.UsePvcAsIvc);
            Assert.IsNotNull(request.AudioEffects);

            var json = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.AreEqual(uint.MaxValue, root.GetProperty("seed").GetUInt32());
            Assert.IsTrue(root.GetProperty("apply_language_text_normalization").GetBoolean());
            Assert.IsTrue(root.GetProperty("use_pvc_as_ivc").GetBoolean());

            var serializedLocators = root.GetProperty("pronunciation_dictionary_locators");
            Assert.AreEqual(3, serializedLocators.GetArrayLength());
            Assert.AreEqual("dict-1", serializedLocators[0].GetProperty("pronunciation_dictionary_id").GetString());
            Assert.AreEqual("ver-1", serializedLocators[0].GetProperty("version_id").GetString());
            Assert.AreEqual("dict-3", serializedLocators[2].GetProperty("pronunciation_dictionary_id").GetString());

            var serializedEffects = root.GetProperty("audio_effects");
            Assert.AreEqual("phone", serializedEffects.GetProperty("filter_preset_id").GetString());
            Assert.AreEqual(0.25f, serializedEffects.GetProperty("distance").GetSingle(), 0.0001f);
            Assert.AreEqual("small_room", serializedEffects.GetProperty("environment_id").GetString());
            Assert.AreEqual("cafe", serializedEffects.GetProperty("background_noise_id").GetString());
            Assert.AreEqual(0.6f, serializedEffects.GetProperty("send_level").GetSingle(), 0.0001f);
            Assert.AreEqual(-0.5f, serializedEffects.GetProperty("pan").GetSingle(), 0.0001f);
        }

        [Test]
        public void Test_04_TextToSpeechRequest_OmitsNullOptionalFields()
        {
            var request = new TextToSpeechRequest(Voice.Adam, "Minimal request");
            var json = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.IsFalse(root.TryGetProperty("seed", out _));
            Assert.IsFalse(root.TryGetProperty("pronunciation_dictionary_locators", out _));
            Assert.IsFalse(root.TryGetProperty("apply_language_text_normalization", out _));
            Assert.IsFalse(root.TryGetProperty("use_pvc_as_ivc", out _));
            Assert.IsFalse(root.TryGetProperty("audio_effects", out _));
        }

        [Test]
        public void Test_05_OutputFormat_LowercaseNames_And_SampleRates()
        {
            var expectedFormats = new Dictionary<OutputFormat, (string LowercaseName, int SampleRate)>
            {
                { OutputFormat.Alaw_8000, ("alaw_8000", 8000) },
                { OutputFormat.MP3_22050_32, ("mp3_22050_32", 22050) },
                { OutputFormat.MP3_24000_48, ("mp3_24000_48", 24000) },
                { OutputFormat.MP3_44100_32, ("mp3_44100_32", 44100) },
                { OutputFormat.MP3_44100_64, ("mp3_44100_64", 44100) },
                { OutputFormat.MP3_44100_96, ("mp3_44100_96", 44100) },
                { OutputFormat.MP3_44100_128, ("mp3_44100_128", 44100) },
                { OutputFormat.MP3_44100_192, ("mp3_44100_192", 44100) },
                { OutputFormat.Opus_48000_32, ("opus_48000_32", 48000) },
                { OutputFormat.Opus_48000_64, ("opus_48000_64", 48000) },
                { OutputFormat.Opus_48000_96, ("opus_48000_96", 48000) },
                { OutputFormat.Opus_48000_128, ("opus_48000_128", 48000) },
                { OutputFormat.Opus_48000_192, ("opus_48000_192", 48000) },
                { OutputFormat.PCM_8000, ("pcm_8000", 8000) },
                { OutputFormat.PCM_16000, ("pcm_16000", 16000) },
                { OutputFormat.PCM_22050, ("pcm_22050", 22050) },
                { OutputFormat.PCM_24000, ("pcm_24000", 24000) },
                { OutputFormat.PCM_32000, ("pcm_32000", 32000) },
                { OutputFormat.PCM_44100, ("pcm_44100", 44100) },
                { OutputFormat.PCM_48000, ("pcm_48000", 48000) },
                { OutputFormat.Ulaw_8000, ("ulaw_8000", 8000) },
                { OutputFormat.WAV_8000, ("wav_8000", 8000) },
                { OutputFormat.WAV_16000, ("wav_16000", 16000) },
                { OutputFormat.WAV_22050, ("wav_22050", 22050) },
                { OutputFormat.WAV_24000, ("wav_24000", 24000) },
                { OutputFormat.WAV_32000, ("wav_32000", 32000) },
                { OutputFormat.WAV_44100, ("wav_44100", 44100) },
                { OutputFormat.WAV_48000, ("wav_48000", 48000) }
            };

            var allValues = Enum.GetValues<OutputFormat>();
            Assert.AreEqual(28, allValues.Length);
            Assert.AreEqual(expectedFormats.Count, allValues.Length);

            foreach (var format in allValues)
            {
                Assert.IsTrue(expectedFormats.TryGetValue(format, out var expected), $"Unexpected OutputFormat: {format}");
                Assert.AreEqual(expected.LowercaseName, format.ToString().ToLowerInvariant());
                Assert.AreEqual(expected.SampleRate, format.GetSampleRate(), $"Sample rate mismatch for {format}");
            }
        }

        [Test]
        public void Test_06_TranscriptionResponse_NormalizedAlignment_Deserialization()
        {
            const string json = """
            {
                "audio_base64": "AQID",
                "alignment": {
                    "characters": ["H", "i"],
                    "character_start_times_seconds": [0.0, 0.1],
                    "character_end_times_seconds": [0.1, 0.2]
                },
                "normalized_alignment": {
                    "characters": ["h", "i"],
                    "character_start_times_seconds": [0.0, 0.12],
                    "character_end_times_seconds": [0.12, 0.25]
                }
            }
            """;

            var response = JsonSerializer.Deserialize<TranscriptionResponse>(json, ElevenLabsClient.JsonSerializationOptions);
            Assert.IsNotNull(response);
            Assert.AreEqual(new byte[] { 1, 2, 3 }, response.AudioBytes.ToArray());

            TimestampedTranscriptCharacter[] alignment = response.Alignment;
            TimestampedTranscriptCharacter[] normalizedAlignment = response.NormalizedAlignment;

            Assert.IsNotNull(alignment);
            Assert.AreEqual(2, alignment.Length);
            Assert.AreEqual("H", alignment[0].Character);

            Assert.IsNotNull(normalizedAlignment);
            Assert.AreEqual(2, normalizedAlignment.Length);
            Assert.AreEqual("h", normalizedAlignment[0].Character);
            Assert.AreEqual(0.12, normalizedAlignment[0].EndTime, 0.0001);
            Assert.AreEqual("i", normalizedAlignment[1].Character);
            Assert.AreEqual(0.25, normalizedAlignment[1].EndTime, 0.0001);
        }

        [Test]
        public void Test_07_VoiceSettings_Defaults_Nullability_And_CloneStrength()
        {
            var defaults = new VoiceSettings();
            Assert.AreEqual(0.5f, defaults.Stability);
            Assert.AreEqual(0.75f, defaults.SimilarityBoost);
            Assert.AreEqual(0.0f, defaults.Style);
            Assert.AreEqual(true, defaults.SpeakerBoost);
            Assert.AreEqual(1.0f, defaults.Speed);
            Assert.IsNull(defaults.CloneStrength);

            // Default JsonSerializerOptions (used by VoicesEndpoint.EditVoiceSettingsAsync) must omit null clone_strength
            var defaultJson = JsonSerializer.Serialize(defaults);
            using (var doc = JsonDocument.Parse(defaultJson))
            {
                Assert.AreEqual(0.5f, doc.RootElement.GetProperty("stability").GetSingle(), 0.0001f);
                Assert.AreEqual(0.75f, doc.RootElement.GetProperty("similarity_boost").GetSingle(), 0.0001f);
                Assert.AreEqual(0.0f, doc.RootElement.GetProperty("style").GetSingle(), 0.0001f);
                Assert.IsTrue(doc.RootElement.GetProperty("use_speaker_boost").GetBoolean());
                Assert.AreEqual(1.0f, doc.RootElement.GetProperty("speed").GetSingle(), 0.0001f);
                Assert.IsFalse(doc.RootElement.TryGetProperty("clone_strength", out _));
            }

            // Explicit null properties are omitted while clone_strength is serialized
            var partial = new VoiceSettings
            {
                Stability = null,
                SimilarityBoost = 0.8f,
                Style = null,
                SpeakerBoost = null,
                Speed = null,
                CloneStrength = 0.5f
            };
            var partialJson = JsonSerializer.Serialize(partial);
            using (var doc = JsonDocument.Parse(partialJson))
            {
                Assert.IsFalse(doc.RootElement.TryGetProperty("stability", out _));
                Assert.AreEqual(0.8f, doc.RootElement.GetProperty("similarity_boost").GetSingle(), 0.0001f);
                Assert.IsFalse(doc.RootElement.TryGetProperty("style", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("use_speaker_boost", out _));
                Assert.IsFalse(doc.RootElement.TryGetProperty("speed", out _));
                Assert.AreEqual(0.5f, doc.RootElement.GetProperty("clone_strength").GetSingle(), 0.0001f);
            }

            // Deserialization with clone_strength and explicit nulls
            const string responseJson = """
            {
                "stability": null,
                "similarity_boost": 0.9,
                "style": 0.1,
                "use_speaker_boost": false,
                "speed": 1.1,
                "clone_strength": 0.4
            }
            """;
            var deserialized = JsonSerializer.Deserialize<VoiceSettings>(responseJson, ElevenLabsClient.JsonSerializationOptions);
            Assert.IsNotNull(deserialized);
            Assert.IsNull(deserialized.Stability);
            Assert.AreEqual(0.9f, deserialized.SimilarityBoost);
            Assert.AreEqual(0.1f, deserialized.Style);
            Assert.AreEqual(false, deserialized.SpeakerBoost);
            Assert.AreEqual(1.1f, deserialized.Speed);
            Assert.AreEqual(0.4f, deserialized.CloneStrength);
        }
    }
}
