using System;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Events
{
    /// <summary>
    /// Event arguments for user update events
    /// </summary>
    public class UserUpdatedEventArgs : EventArgs
    {
        /// <summary>
        /// The updated user
        /// </summary>
        public User User { get; }

        /// <summary>
        /// Initializes a new instance of UserUpdatedEventArgs
        /// </summary>
        /// <param name="user">The updated user</param>
        public UserUpdatedEventArgs(User user)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
        }
    }
}
