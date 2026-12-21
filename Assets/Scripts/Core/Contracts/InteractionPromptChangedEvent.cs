namespace TestGame.Core
{
    /// <summary>
    /// Interaction prompt to show in the HUD. Empty text hides the prompt.
    /// Raised through <see cref="GameEvents.RaiseInteractionPromptChanged"/>.
    /// </summary>
    public readonly struct InteractionPromptChangedEvent
    {
        public string Text { get; }

        public bool IsVisible => !string.IsNullOrEmpty(Text);

        public InteractionPromptChangedEvent(string text)
        {
            Text = text ?? string.Empty;
        }

        public static InteractionPromptChangedEvent Hidden => new InteractionPromptChangedEvent(string.Empty);
    }
}
