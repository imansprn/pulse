using System;
using Pulse.Abstractions.Models;
using MetaTrader4.Manager.Contracts.Configuration;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Mappers
{
    /// <summary>
    /// Maps MetaTrader4.Manager.Contracts.Configuration.Group to Pulse.Abstractions.Models.Group
    /// </summary>
    public static class GroupMapper
    {
        /// <summary>
        /// Map Configuration.Group to Group
        /// </summary>
        public static Group Map(Group? source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new Group
            {
                Name = source.Name ?? string.Empty,
                Enable = source.Enable != 0,
                Description = source.Company ?? string.Empty
            };
        }
    }
}
