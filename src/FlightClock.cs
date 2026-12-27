using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace Lilac
{
    // A transparent window that changes position at each composition can
    // miss every other WPF rendering event. Only while flying, request a
    // periodic wake for this window without changing system timer resolution.
    internal sealed class FlightClock : WaitHandle
    {
        const uint HighResolution = 2, SynchronizeAndSet = 0x00100002;
        const int PeriodMs = 16;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern SafeWaitHandle CreateWaitableTimerEx(IntPtr attributes, string name, uint flags, uint access);
        [DllImport("kernel32.dll")]
        static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long first, int period,
            IntPtr callback, IntPtr state, bool wakeComputer);

        readonly Dispatcher dispatcher;
        readonly Action tick, deliver;
        RegisteredWaitHandle listener;
        int queued;
        volatile bool stopped;

        FlightClock(SafeWaitHandle handle, Dispatcher dispatcher, Action tick)
        {
            SafeWaitHandle = handle;
            this.dispatcher = dispatcher;
            this.tick = tick;
            deliver = Deliver;
        }

        internal static FlightClock Start(Dispatcher dispatcher, Action tick)
        {
            // Older Windows builds reject the high-resolution flag. The
            // normal composition clock is still available on those machines.
            var handle = CreateWaitableTimerEx(IntPtr.Zero, null, HighResolution, SynchronizeAndSet);
            long first = -PeriodMs * TimeSpan.TicksPerMillisecond;
            if (handle.IsInvalid || !SetWaitableTimer(handle, ref first, PeriodMs, IntPtr.Zero, IntPtr.Zero, false))
            {
                handle.Dispose();
                return null;
            }
            var clock = new FlightClock(handle, dispatcher, tick);
            try
            {
                clock.listener = ThreadPool.RegisterWaitForSingleObject(clock, clock.Queue, null, Timeout.Infinite, false);
                return clock;
            }
            catch
            {
                clock.Dispose();
                throw;
            }
        }

        void Queue(object state, bool timedOut)
        {
            // No model or visual access on the worker. Coalesce while the UI
            // is busy, then sample the current pointer on the owning thread.
            if (stopped || dispatcher.HasShutdownStarted || Interlocked.Exchange(ref queued, 1) != 0) return;
            dispatcher.BeginInvoke(DispatcherPriority.Render, deliver);
        }

        void Deliver()
        {
            Interlocked.Exchange(ref queued, 0);
            if (!stopped) tick();
        }

        protected override void Dispose(bool disposing)
        {
            stopped = true;
            if (disposing && listener != null)
            {
                listener.Unregister(null);
                listener = null;
            }
            base.Dispose(disposing);
        }
    }
}
