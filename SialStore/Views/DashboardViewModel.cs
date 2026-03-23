using System;
using System.ComponentModel;
using System.Windows.Threading;

public class DashboardViewModel : INotifyPropertyChanged
{
    private string _currentTime;
    public string CurrentTime
    {
        get => _currentTime;
        set { _currentTime = value; OnPropertyChanged(nameof(CurrentTime)); }
    }

    public DashboardViewModel()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (s, e) => CurrentTime = DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy");
        timer.Start();
    }

    public event PropertyChangedEventHandler PropertyChanged;
    protected void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
