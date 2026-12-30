namespace YachtDice.Models
{
    /// <summary>
    /// A passkey of the list of passkeys of the player.
    /// </summary>
    public class PasskeyRow
    {
        /// <summary>
        /// Gets or sets the identifier of the passkey.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the name of the passkey that the player sees.
        /// </summary>
        public string Name { get; set; }
    }
}
