// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace ElevenLabs.PronunciationDictionaries
{
    public enum PronunciationDictionaryWorkspaceAccess
    {
        [EnumMember(Value = "admin")]
        Admin,

        [EnumMember(Value = "editor")]
        Editor,

        [EnumMember(Value = "commenter")]
        Commenter,

        [EnumMember(Value = "viewer")]
        Viewer
    }

    public enum PronunciationDictionarySort
    {
        [EnumMember(Value = "creation_time_unix")]
        CreationTimeUnix,

        [EnumMember(Value = "name")]
        Name
    }

    public enum PronunciationDictionarySortDirection
    {
        [EnumMember(Value = "ascending")]
        Ascending,

        [EnumMember(Value = "descending")]
        Descending
    }

    internal static class PronunciationDictionaryEnumExtensions
    {
        internal static string ToApiString(this PronunciationDictionaryWorkspaceAccess access) => access switch
        {
            PronunciationDictionaryWorkspaceAccess.Admin => "admin",
            PronunciationDictionaryWorkspaceAccess.Editor => "editor",
            PronunciationDictionaryWorkspaceAccess.Commenter => "commenter",
            PronunciationDictionaryWorkspaceAccess.Viewer => "viewer",
            _ => throw new ArgumentOutOfRangeException(nameof(access), access, null)
        };

        internal static string ToApiString(this PronunciationDictionarySort sort) => sort switch
        {
            PronunciationDictionarySort.CreationTimeUnix => "creation_time_unix",
            PronunciationDictionarySort.Name => "name",
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, null)
        };

        internal static string ToApiString(this PronunciationDictionarySortDirection direction) => direction switch
        {
            PronunciationDictionarySortDirection.Ascending => "ascending",
            PronunciationDictionarySortDirection.Descending => "descending",
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
        };
    }

    public sealed class PronunciationDictionariesResponse
    {
        [JsonInclude]
        [JsonPropertyName("pronunciation_dictionaries")]
        public IReadOnlyList<PronunciationDictionary> PronunciationDictionaries { get; private set; }

        [JsonInclude]
        [JsonPropertyName("next_cursor")]
        public string NextCursor { get; private set; }

        [JsonInclude]
        [JsonPropertyName("has_more")]
        public bool HasMore { get; private set; }
    }

    public sealed record PronunciationDictionaryWithRules
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("latest_version_id")]
        public string LatestVersionId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("latest_version_rules_num")]
        public int LatestVersionRulesNum { get; private set; }

        [JsonInclude]
        [JsonPropertyName("name")]
        public string Name { get; private set; }

        [JsonInclude]
        [JsonPropertyName("permission_on_resource")]
        public string PermissionOnResource { get; private set; }

        [JsonInclude]
        [JsonPropertyName("created_by")]
        public string CreatedBy { get; private set; }

        [JsonInclude]
        [JsonPropertyName("creation_time_unix")]
        public long CreationTimeUnix { get; private set; }

        [JsonIgnore]
        public DateTime CreationTime
            => DateTimeOffset.FromUnixTimeSeconds(CreationTimeUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("archived_time_unix")]
        public long? ArchivedTimeUnix { get; private set; }

        [JsonIgnore]
        public DateTime? ArchivedTime
            => ArchivedTimeUnix.HasValue
                ? DateTimeOffset.FromUnixTimeSeconds(ArchivedTimeUnix.Value).DateTime
                : null;

        [JsonInclude]
        [JsonPropertyName("description")]
        public string Description { get; private set; }

        [JsonInclude]
        [JsonPropertyName("rules")]
        public IReadOnlyList<PronunciationDictionaryRule> Rules { get; private set; }

        public static implicit operator PronunciationDictionaryLocator(PronunciationDictionaryWithRules dict)
            => new(dict.Id, dict.LatestVersionId);
    }

    public sealed record AddPronunciationDictionaryResponse
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("name")]
        public string Name { get; private set; }

        [JsonInclude]
        [JsonPropertyName("created_by")]
        public string CreatedBy { get; private set; }

        [JsonInclude]
        [JsonPropertyName("creation_time_unix")]
        public long CreationTimeUnix { get; private set; }

        [JsonIgnore]
        public DateTime CreationTime
            => DateTimeOffset.FromUnixTimeSeconds(CreationTimeUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("version_id")]
        public string VersionId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("version_rules_num")]
        public int VersionRulesNum { get; private set; }

        [JsonInclude]
        [JsonPropertyName("permission_on_resource")]
        public string PermissionOnResource { get; private set; }

        [JsonInclude]
        [JsonPropertyName("description")]
        public string Description { get; private set; }

        public static implicit operator PronunciationDictionaryLocator(AddPronunciationDictionaryResponse dict)
            => new(dict.Id, dict.VersionId);
    }

    public sealed record PronunciationDictionaryRulesResponse
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("version_id")]
        public string VersionId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("version_rules_num")]
        public int VersionRulesNum { get; private set; }

        public static implicit operator PronunciationDictionaryLocator(PronunciationDictionaryRulesResponse dict)
            => new(dict.Id, dict.VersionId);
    }

    public sealed class AddPronunciationDictionaryFromFileRequest : IDisposable
    {
        private readonly bool ownsStream;
        private bool isDisposed;

        public AddPronunciationDictionaryFromFileRequest(
            string name,
            Stream fileStream = null,
            string fileName = "dictionary.pls",
            string description = null,
            PronunciationDictionaryWorkspaceAccess? workspaceAccess = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            Name = name;
            FileStream = fileStream;
            FileName = string.IsNullOrWhiteSpace(fileName) ? "dictionary.pls" : fileName;
            Description = description;
            WorkspaceAccess = workspaceAccess;
        }

        public AddPronunciationDictionaryFromFileRequest(
            string name,
            string filePath,
            string description = null,
            PronunciationDictionaryWorkspaceAccess? workspaceAccess = null)
            : this(
                name,
                string.IsNullOrWhiteSpace(filePath) ? null : File.OpenRead(filePath),
                string.IsNullOrWhiteSpace(filePath) ? "dictionary.pls" : Path.GetFileName(filePath),
                description,
                workspaceAccess)
        {
            ownsStream = FileStream != null;
        }

        public string Name { get; }

        public Stream FileStream { get; }

        public string FileName { get; }

        public string Description { get; }

        public PronunciationDictionaryWorkspaceAccess? WorkspaceAccess { get; }

        public void Dispose()
        {
            if (!isDisposed)
            {
                if (ownsStream)
                {
                    FileStream?.Dispose();
                }

                isDisposed = true;
            }
        }
    }

    public sealed class AddPronunciationDictionaryFromRulesRequest
    {
        public AddPronunciationDictionaryFromRulesRequest(
            string name,
            IEnumerable<PronunciationDictionaryRule> rules,
            string description = null,
            PronunciationDictionaryWorkspaceAccess? workspaceAccess = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            Name = name;
            Rules = rules.ToList();
            Description = description;
            WorkspaceAccess = workspaceAccess;
        }

        [JsonPropertyName("name")]
        public string Name { get; }

        [JsonPropertyName("rules")]
        public IReadOnlyList<PronunciationDictionaryRule> Rules { get; }

        [JsonPropertyName("description")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Description { get; }

        [JsonPropertyName("workspace_access")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PronunciationDictionaryWorkspaceAccess? WorkspaceAccess { get; }
    }

    public sealed class UpdatePronunciationDictionaryRequest
    {
        public UpdatePronunciationDictionaryRequest(string name = null, bool? archived = null)
        {
            Name = name;
            Archived = archived;
        }

        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string Name { get; }

        [JsonPropertyName("archived")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Archived { get; }
    }

    internal sealed class PronunciationDictionaryRulesRequest
    {
        public PronunciationDictionaryRulesRequest(IReadOnlyList<PronunciationDictionaryRule> rules)
        {
            Rules = rules;
        }

        [JsonPropertyName("rules")]
        public IReadOnlyList<PronunciationDictionaryRule> Rules { get; }
    }

    internal sealed class RemovePronunciationDictionaryRulesRequest
    {
        public RemovePronunciationDictionaryRulesRequest(IReadOnlyList<string> ruleStrings)
        {
            RuleStrings = ruleStrings;
        }

        [JsonPropertyName("rule_strings")]
        public IReadOnlyList<string> RuleStrings { get; }
    }
}
