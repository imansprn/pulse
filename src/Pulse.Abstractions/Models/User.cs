using System;

namespace Pulse.Abstractions.Models
{
    /// <summary>
    /// Represents a MT4 user/account
    /// </summary>
    public class User
    {
        public int Login { get; set; }
        public string Group { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Zipcode { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int Leverage { get; set; }
        public bool Enable { get; set; }
        public bool EnableChangePassword { get; set; }
        public bool EnableReadOnly { get; set; }
        public double Balance { get; set; }
        public double Credit { get; set; }
        public double PreviousBalance { get; set; }
        public double PreviousEquity { get; set; }
        public double PreviousMonthBalance { get; set; }
        public double PreviousMonthEquity { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime LastDate { get; set; }
        public string LastIp { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public int Status { get; set; }
    }
    
    /// <summary>
    /// Represents an online user
    /// </summary>
    public class OnlineUser
    {
        public int Login { get; set; }
        public string Group { get; set; } = string.Empty;
        public string Ip { get; set; } = string.Empty;
        public bool Enable { get; set; }
    }
}

