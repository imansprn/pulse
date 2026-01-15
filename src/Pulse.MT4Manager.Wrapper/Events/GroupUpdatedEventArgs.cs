using System;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Events
{
    /// <summary>
    /// Event arguments for group update events
    /// </summary>
    public class GroupUpdatedEventArgs : EventArgs
    {
        /// <summary>
        /// The updated group
        /// </summary>
        public Group Group { get; }

        /// <summary>
        /// Initializes a new instance of GroupUpdatedEventArgs
        /// </summary>
        /// <param name="group">The updated group</param>
        public GroupUpdatedEventArgs(Group group)
        {
            Group = group ?? throw new ArgumentNullException(nameof(group));
        }
    }
}
