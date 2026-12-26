namespace YachtDice.Server.Data.Repositories
{
    /// <summary>
    /// Saves the friendships between players, besides finding them.
    /// </summary>
    public interface IFriendRepository : IFriendRequestRepository
    {
        /// <summary>
        /// Saves a new friendship.
        /// </summary>
        /// <param name="friendship">Friendship to save, with the two players and its status.</param>
        void Add(Friendship friendship);

        /// <summary>
        /// Changes the status of a friendship.
        /// </summary>
        /// <param name="friendship">Friendship that already exists, with its new status.</param>
        void UpdateStatus(Friendship friendship);

        /// <summary>
        /// Deletes a friendship.
        /// </summary>
        /// <param name="friendship">Friendship to delete, identified by its two players.</param>
        void Remove(Friendship friendship);
    }
}
