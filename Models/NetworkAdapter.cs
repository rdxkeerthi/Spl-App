using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AIBrowser.Models
{
    /// <summary>
    /// Represents a network adapter with all relevant information
    /// </summary>
    public class NetworkAdapter : INotifyPropertyChanged
    {
        private bool _isSelected;
        private string _status = "Unknown";

        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int InterfaceIndex { get; set; }
        public Guid InterfaceGuid { get; set; }
        public string IPv4Address { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string PnpDeviceId { get; set; } = string.Empty;
        public bool IsUsb { get; set; }
        public bool IsWiFi { get; set; }
        public bool IsActive { get; set; }
        public long Speed { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Display name with USB tag if applicable
        /// </summary>
        public string DisplayName
        {
            get
            {
                var tag = IsUsb ? " [USB Wi-Fi]" : IsWiFi ? " [Internal Wi-Fi]" : "";
                return $"{Description}{tag}";
            }
        }

        /// <summary>
        /// Summary information for display
        /// </summary>
        public string Summary => $"{IPv4Address} - {MacAddress}";

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
