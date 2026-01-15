using System;
using Pulse.Abstractions.Models;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Mappers
{
    /// <summary>
    /// Maps MetaTrader4.Manager.Contracts.UserRecord to Pulse.Abstractions.Models.User
    /// </summary>
    public static class UserMapper
    {
        /// <summary>
        /// Map UserRecord to User
        /// </summary>
        public static User Map(UserRecord? source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new User
            {
                Login = source.Login,
                Group = source.Group ?? string.Empty,
                Name = source.Name ?? string.Empty,
                Phone = source.Phone ?? string.Empty,
                Email = source.Email ?? string.Empty,
                Address = source.Address ?? string.Empty,
                City = source.City ?? string.Empty,
                State = source.State ?? string.Empty,
                Zipcode = source.ZipCode ?? string.Empty,
                Country = source.Country ?? string.Empty,
                Leverage = source.Leverage,
                Enable = source.Enable != 0,
                EnableChangePassword = source.EnableChangePassword != 0,
                EnableReadOnly = source.EnableReadOnly != 0,
                Balance = source.Balance,
                Credit = source.Credit,
                PreviousBalance = source.PrevBalance,
                PreviousEquity = source.PrevEquity,
                PreviousMonthBalance = source.PrevMonthBalance,
                PreviousMonthEquity = source.PrevMonthEquity,
                RegistrationDate = DateTimeOffset.FromUnixTimeSeconds(source.Regdate).DateTime,
                LastDate = DateTimeOffset.FromUnixTimeSeconds(source.LastDate).DateTime,
                LastIp = source.LastIp.ToString(),
                Comment = source.Comment ?? string.Empty,
                Status = int.TryParse(source.Status, out var status) ? status : 0
            };
        }
    }
}
