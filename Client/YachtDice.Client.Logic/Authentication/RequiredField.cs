namespace YachtDice.Client.Logic.Authentication
{
    /// <summary>
    /// A field that the player cannot leave empty, with the text that was written in it.
    /// </summary>
    public sealed class RequiredField
    {
        /// <summary>
        /// Initializes the field with its text.
        /// </summary>
        /// <param name="kind">Field of the form.</param>
        /// <param name="text">Text written by the player.</param>
        public RequiredField(AccountField kind, string text)
        {
            Kind = kind;
            IsEmpty = string.IsNullOrWhiteSpace(text);
        }

        /// <summary>
        /// Gets which field of the form it is.
        /// </summary>
        public AccountField Kind { get; }

        /// <summary>
        /// Gets a value indicating whether the player left the field empty or wrote only spaces.
        /// </summary>
        public bool IsEmpty { get; }
    }
}
