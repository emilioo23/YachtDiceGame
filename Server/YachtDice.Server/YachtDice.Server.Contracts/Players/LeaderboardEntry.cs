using System.Runtime.Serialization;

namespace YachtDice.Server.Contracts.Players
{
    /// <summary>
    /// One row of the ranking of players, as seen by the client.
    /// </summary>
    [DataContract(Namespace = ServiceNamespaces.Contracts)]
    public class LeaderboardEntry
    {
        /// <summary>
        /// Place of the player in the ranking, starting at 1.
        /// </summary>
        [DataMember]
        public int Position { get; set; }

        /// <summary>
        /// Display name of the player.
        /// </summary>
        [DataMember]
        public string DisplayName { get; set; }

        /// <summary>
        /// Identifier of the avatar of the player.
        /// </summary>
        [DataMember]
        public int AvatarId { get; set; }

        /// <summary>
        /// Sum of the final scores of all the games of the player.
        /// </summary>
        [DataMember]
        public int TotalPoints { get; set; }

        /// <summary>
        /// Number of games won by the player.
        /// </summary>
        [DataMember]
        public int Wins { get; set; }

        /// <summary>
        /// Number of games that the player finished.
        /// </summary>
        [DataMember]
        public int GamesPlayed { get; set; }

        /// <summary>
        /// Level of the player.
        /// </summary>
        [DataMember]
        public int Level { get; set; }
    }
}
