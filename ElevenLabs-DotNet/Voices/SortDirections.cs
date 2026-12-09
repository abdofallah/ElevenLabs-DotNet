// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.Serialization;

namespace ElevenLabs.Voices
{
    public enum SortDirections
    {
        /// <summary>
        /// Sort in ascending order.
        /// </summary>
        [EnumMember(Value = "asc")]
        Ascending,
        /// <summary>
        /// Sort in descending order.
        /// </summary>
        [EnumMember(Value = "desc")]
        Descending
    }
}
