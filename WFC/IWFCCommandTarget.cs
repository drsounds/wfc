namespace DrSounds.WFC
{
    /// <summary>An object that can handle commands, like the MFC <c>CCmdTarget</c> class.</summary>
    public interface IWFCCommandTarget
    {
        /// <summary>Offers a command to this object.</summary>
        /// <param name="message">The command, or a question about it.</param>
        /// <returns>Whether the message was handled, which ends the route.</returns>
        bool OnCmdMsg(WFCCommandMessage message);
    }
}
