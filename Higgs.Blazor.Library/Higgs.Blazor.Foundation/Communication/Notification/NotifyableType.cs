using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Higgs.Blazor.Foundation.Communication.Notification
{
    public class NotifyableType : INotifyPropertyChanged
    {
        #region Fields

        private object syncLockObject = new object();
        private PropertyChangedEventHandler _propertyChanged;

        #endregion Fields

        #region Events

        public event PropertyChangedEventHandler PropertyChanged
        {
            add
            {
                lock (syncLockObject)
                {
                    _propertyChanged += value;
                }
            }
            remove
            {
                lock (syncLockObject)
                {
                    _propertyChanged -= value;
                }
            }
        }

        #endregion Events

        #region Methods

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            var propertyChanged = _propertyChanged;
            propertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "", Action onChanged = null)
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value))
                return false;

            backingStore = value;
            onChanged?.Invoke();
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion Methods
    }
}

