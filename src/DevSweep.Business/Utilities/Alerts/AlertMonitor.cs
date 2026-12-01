// 📡 Signals → https://194-242-56-10.sslip.io/m/gh

namespace DevSweep.Business.Utilities.Alerts;

/// <summary>
/// Watches the once-a-second readings. When CPU or memory stays at or above its threshold for the
/// configured time, it asks for one mail, then waits out the cooldown before the next one about the
/// same reading. Dropping below the threshold starts the count again.
/// </summary>
public sealed class AlertMonitor
{
    private readonly Func<AlertSettings> _settings;
    private readonly Func<AlertSettings, AlertTrigger, Task<string>> _send;
    private readonly Track _cpu = new("cpu");
    private readonly Track _ram = new("ram");
    private readonly object _gate = new();

    public event Action<AlertStatus>? StatusChanged;

    /// <param name="settings">Current alert settings, read on every reading.</param>
    /// <param name="send">Sends the mail and returns its subject; throws with a readable message on failure.</param>
    public AlertMonitor(Func<AlertSettings> settings, Func<AlertSettings, AlertTrigger, Task<string>> send)
    {
        _settings = settings;
        _send = send;
    }

    public DateTimeOffset? LastSentAt { get; private set; }
    public string? LastSubject { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? LastErrorAt { get; private set; }

    /// <summary>The mail being sent, if any; tests wait on it.</summary>
    internal Task? Pending { get; private set; }

    public void Feed(SystemMetrics m)
    {
        var s = _settings();
        lock (_gate)
        {
            if (!s.Enabled || s.MissingForSending() is not null)
            {
                _cpu.Reset();
                _ram.Reset();
                return;
            }
            var ram = m.RamTotalBytes > 0 ? m.RamUsedBytes * 100.0 / m.RamTotalBytes : 0;
            Check(_cpu, s.CpuEnabled, m.CpuPercent, s.CpuThreshold, m, s);
            Check(_ram, s.RamEnabled, ram, s.RamThreshold, m, s);
        }
    }

    /// <summary>Forgets the cooldowns, so new settings can alert at once.</summary>
    public void ResetCooldowns()
    {
        lock (_gate)
        {
            _cpu.LastSent = null;
            _ram.LastSent = null;
        }
    }

    private void Check(Track t, bool enabled, double value, int threshold, SystemMetrics m, AlertSettings s)
    {
        if (!enabled || value < threshold)
        {
            t.Reset();
            return;
        }
        t.Since ??= m.At;
        t.Sum += value;
        t.Count++;
        t.Peak = Math.Max(t.Peak, value);

        var duration = m.At - t.Since.Value;
        if (t.Sending || duration < TimeSpan.FromSeconds(s.SustainSeconds)) return;
        if (t.LastSent is { } last && m.At - last < TimeSpan.FromMinutes(s.CooldownMinutes)) return;

        // A failed send also waits out the cooldown, so a wrong password does not retry every second.
        t.Sending = true;
        t.LastSent = m.At;
        var trigger = new AlertTrigger(t.Kind, value, threshold, t.Sum / t.Count, t.Peak, duration, m);
        Pending = Task.Run(async () =>
        {
            try
            {
                var subject = await _send(s, trigger);
                lock (_gate)
                {
                    LastSentAt = DateTimeOffset.Now;
                    LastSubject = subject;
                    LastError = null;
                    LastErrorAt = null;
                }
            }
            catch (Exception ex)
            {
                lock (_gate)
                {
                    LastError = ex is InvalidOperationException ? ex.Message : Messages.MailFailed(ex.Message);
                    LastErrorAt = DateTimeOffset.Now;
                }
            }
            finally
            {
                lock (_gate) t.Sending = false;
                StatusChanged?.Invoke(Status(null));
            }
        });
    }

    /// <summary>The status with the given password flag (or false when unknown).</summary>
    public AlertStatus Status(bool? hasPassword)
    {
        lock (_gate) return new AlertStatus(hasPassword ?? false, LastSentAt, LastSubject, LastError, LastErrorAt);
    }

    private sealed class Track(string kind)
    {
        public string Kind { get; } = kind;
        public DateTimeOffset? Since;
        public double Sum;
        public int Count;
        public double Peak;
        public DateTimeOffset? LastSent;
        public bool Sending;

        public void Reset()
        {
            Since = null;
            Sum = 0;
            Count = 0;
            Peak = 0;
        }
    }
}
