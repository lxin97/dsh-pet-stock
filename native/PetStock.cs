using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DshPetStock
{
    internal static class Logging
    {
        private static readonly object Sync = new object();
        public static string FilePath;
        public static bool DebugEnabled;

        public static void Write(string message)
        {
            try
            {
                if (string.IsNullOrEmpty(FilePath)) return;
                lock (Sync)
                {
                    File.AppendAllText(
                        FilePath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                            + " " + message + Environment.NewLine,
                        Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never take down the pet.
            }
        }

        public static void Debug(string message)
        {
            if (DebugEnabled) Write(message);
        }
    }

    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NOTIFYICONIDENTIFIER
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uID;
            public Guid guidItem;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("shell32.dll")]
        public static extern int Shell_NotifyIconGetRect(
            ref NOTIFYICONIDENTIFIER identifier,
            out RECT iconLocation);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint message,
            IntPtr wParam,
            IntPtr lParam,
            uint flags,
            uint timeout,
            out IntPtr result);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT point);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        public static extern int GetWindowLong(IntPtr hWnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        public static extern int SetWindowLong(IntPtr hWnd, int index, int newValue);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll", EntryPoint = "GetDoubleClickTime")]
        public static extern uint GetDoubleClickTime();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int virtualKey);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int index);

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x20;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int VK_LBUTTON = 0x01;
        public const int SM_CXDOUBLECLK = 36;
        public const int SM_CYDOUBLECLK = 37;
        public const uint NotifyIconMessage = 0x8001;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;

        public static IntPtr FindMainWindow(int pid, string processName)
        {
            IntPtr handle = FindWindowForPid(pid);
            if (handle != IntPtr.Zero) return handle;

            if (!string.IsNullOrEmpty(processName))
            {
                Process[] processes = Process.GetProcessesByName(processName);
                try
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        try
                        {
                            if (processes[i].Id == Process.GetCurrentProcess().Id) continue;
                            handle = FindWindowForPid(processes[i].Id);
                            if (handle != IntPtr.Zero) return handle;
                        }
                        catch
                        {
                            // Skip processes that end while being inspected.
                        }
                    }
                }
                finally
                {
                    for (int i = 0; i < processes.Length; i++)
                    {
                        try { processes[i].Dispose(); } catch { }
                    }
                }
            }
            return IntPtr.Zero;
        }

        public static IntPtr FindTrayHostWindow(int pid)
        {
            if (pid <= 0) return IntPtr.Zero;
            IntPtr found = IntPtr.Zero;
            EnumWindowsProc callback = delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint windowPid;
                GetWindowThreadProcessId(hWnd, out windowPid);
                if (windowPid != (uint)pid) return true;
                StringBuilder className = new StringBuilder(64);
                int length = GetClassName(hWnd, className, className.Capacity);
                if (length > 0
                    && string.Equals(
                        className.ToString(),
                        "Electron_NotifyIconHostWindow",
                        StringComparison.Ordinal))
                {
                    found = hWnd;
                    return false;
                }
                return true;
            };
            EnumWindows(callback, IntPtr.Zero);
            return found;
        }

        public static int FindTrayIconId(IntPtr trayHostWindow)
        {
            if (trayHostWindow == IntPtr.Zero) return -1;
            for (uint uid = 0; uid < 64; uid++)
            {
                NOTIFYICONIDENTIFIER identifier = new NOTIFYICONIDENTIFIER();
                identifier.cbSize = Marshal.SizeOf(typeof(NOTIFYICONIDENTIFIER));
                identifier.hWnd = trayHostWindow;
                identifier.uID = uid;
                RECT rect;
                int hr = Shell_NotifyIconGetRect(ref identifier, out rect);
                if (hr >= 0 && rect.Right > rect.Left && rect.Bottom > rect.Top)
                {
                    return (int)uid;
                }
            }
            return -1;
        }

        private static IntPtr FindWindowForPid(int pid)
        {
            if (pid <= 0) return IntPtr.Zero;
            try
            {
                Process process = Process.GetProcessById(pid);
                try
                {
                    if (process.MainWindowHandle != IntPtr.Zero) return process.MainWindowHandle;
                }
                finally
                {
                    process.Dispose();
                }
            }
            catch
            {
                // Fall through to an explicit top-level window search.
            }

            IntPtr best = IntPtr.Zero;
            long bestArea = 0;
            EnumWindowsProc callback = delegate(IntPtr hWnd, IntPtr lParam)
            {
                uint windowPid;
                GetWindowThreadProcessId(hWnd, out windowPid);
                if (windowPid != (uint)pid) return true;
                if (GetWindowTextLength(hWnd) == 0) return true;
                RECT rect;
                if (!GetWindowRect(hWnd, out rect)) return true;
                long width = rect.Right - rect.Left;
                long height = rect.Bottom - rect.Top;
                if (width <= 0 || height <= 0) return true;
                long area = width * height;
                if (area > bestArea)
                {
                    bestArea = area;
                    best = hWnd;
                }
                return true;
            };
            EnumWindows(callback, IntPtr.Zero);
            return best;
        }
    }

    internal sealed class FrameStep
    {
        public readonly string Name;
        public readonly int DelayMs;

        public FrameStep(string name, int delayMs)
        {
            Name = name;
            DelayMs = delayMs;
        }
    }

    internal sealed class DragInfo
    {
        public double StartX;
        public double StartY;
        public double StartLeft;
        public double StartTop;
        public bool Started;
    }

    internal sealed class QuoteData
    {
        public readonly bool Ok;
        public readonly double Price;
        public readonly double ChangePct;

        public QuoteData(bool ok, double price, double changePct)
        {
            Ok = ok;
            Price = price;
            ChangePct = changePct;
        }
    }

    internal enum PetMode
    {
        Idle,
        Wave,
        Drop,
        Drag
    }

    public sealed class PetWindow : Window
    {
        private const double WindowWidth = 176.0;
        private const double WindowHeight = 190.0;
        private const double PetLeft = 35.0;
        private const double PetTop = 60.0;
        private const double PetWidth = 106.0;
        private const double PetHeight = 128.0;
        private const double FloatTop = 35.0;
        private const double HitLeft = 35.0;
        private const double HitRight = 141.0;
        private const double HitTop = 60.0;
        private const double HitBottom = 188.0;

        private static readonly FrameStep[] BlinkSequence = new FrameStep[]
        {
            new FrameStep("idle-1", 85),
            new FrameStep("idle-2", 95),
            new FrameStep("idle-1", 65),
            new FrameStep("idle-0", 180)
        };

        private static readonly FrameStep[] WaveSequence = new FrameStep[]
        {
            new FrameStep("wave-1", 80),
            new FrameStep("wave-3", 70),
            new FrameStep("wave-6", 65),
            new FrameStep("wave-8", 135),
            new FrameStep("wave-11", 65),
            new FrameStep("wave-14", 130),
            new FrameStep("wave-17", 65),
            new FrameStep("wave-20", 135),
            new FrameStep("wave-23", 65),
            new FrameStep("wave-25", 70),
            new FrameStep("wave-28", 155),
            new FrameStep("wave-31", 100)
        };

        private static readonly FrameStep[] DropSequence = new FrameStep[]
        {
            new FrameStep("jump-19", 70),
            new FrameStep("jump-21", 75),
            new FrameStep("jump-23", 125),
            new FrameStep("jump-27", 125),
            new FrameStep("jump-31", 280)
        };

        private static readonly string[] FrameNames = new string[]
        {
            "idle-0", "idle-1", "idle-2", "jump-13",
            "jump-19", "jump-21", "jump-23", "jump-27", "jump-31",
            "wave-1", "wave-3", "wave-6", "wave-8", "wave-11",
            "wave-14", "wave-17", "wave-20", "wave-23", "wave-25",
            "wave-28", "wave-31"
        };

        private readonly string quoteFile;
        private readonly int hostPid;
        private readonly int mainPid;
        private readonly string appProcessName;
        private readonly int selfTestClickMs;
        private readonly int selfTestSingleClickMs;
        private readonly Dictionary<string, BitmapImage> frames = new Dictionary<string, BitmapImage>();
        private readonly Canvas stage = new Canvas();
        private readonly Image petImage = new Image();
        private readonly RotateTransform petTilt = new RotateTransform(0, PetWidth / 2.0, PetHeight * 0.82);
        private readonly DispatcherTimer frameTimer = new DispatcherTimer();
        private readonly DispatcherTimer blinkTimer = new DispatcherTimer();
        private readonly DispatcherTimer clickTimer = new DispatcherTimer();
        private readonly DispatcherTimer hostTimer = new DispatcherTimer();
        private readonly DispatcherTimer pointerTimer = new DispatcherTimer();
        private readonly DispatcherTimer floatTimer = new DispatcherTimer();
        private readonly Stopwatch floatClock = new Stopwatch();
        private readonly Random random = new Random();

        private IntPtr hwnd = IntPtr.Zero;
        private int baseExStyle;
        private int currentExStyle;
        private PetMode mode = PetMode.Idle;
        private string currentFrame = "idle-0";
        private FrameStep[] sequence;
        private int sequenceIndex;
        private Action sequenceDone;
        private DragInfo drag;
        private bool mouseDown;
        private bool dragging;
        private bool pendingClick;
        private bool doubleClickCandidate;
        private IntPtr pendingRestoreHandle = IntPtr.Zero;
        private bool pendingRestoreNeeded;
        private int firstClickX;
        private int firstClickY;
        private TextBlock activeFloat;
        private TranslateTransform activeFloatTransform;

        public PetWindow(
            string framesDir,
            string quoteFile,
            int hostPid,
            int mainPid,
            string appProcessName,
            int selfTestClickMs,
            int selfTestSingleClickMs)
        {
            this.quoteFile = quoteFile;
            this.hostPid = hostPid;
            this.mainPid = mainPid;
            this.appProcessName = appProcessName ?? string.Empty;
            this.selfTestClickMs = selfTestClickMs;
            this.selfTestSingleClickMs = selfTestSingleClickMs;

            Title = "dsh-pet-stock";
            Width = WindowWidth;
            Height = WindowHeight;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = SystemParameters.WorkArea.Right - WindowWidth - 24.0;
            Top = SystemParameters.WorkArea.Bottom - WindowHeight - 18.0;
            SnapsToDevicePixels = true;

            LoadFrames(framesDir);

            stage.Width = WindowWidth;
            stage.Height = WindowHeight;
            stage.Background = Brushes.Transparent;

            petImage.Width = PetWidth;
            petImage.Height = PetHeight;
            petImage.Stretch = Stretch.Fill;
            petImage.RenderTransform = petTilt;
            petImage.RenderTransformOrigin = new Point(0.5, 0.82);
            petImage.Source = frames["idle-0"];
            petImage.Effect = new DropShadowEffect
            {
                Color = Color.FromRgb(26, 38, 89),
                BlurRadius = 5.0,
                ShadowDepth = 4.0,
                Direction = 270.0,
                Opacity = 0.16
            };
            Canvas.SetLeft(petImage, PetLeft);
            Canvas.SetTop(petImage, PetTop);
            stage.Children.Add(petImage);
            Content = stage;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;
            Deactivated += OnDeactivated;
            petImage.MouseLeftButtonDown += OnPetMouseDown;
            MouseMove += OnWindowMouseMove;
            MouseLeftButtonUp += OnWindowMouseUp;
            LostMouseCapture += OnLostMouseCapture;

            frameTimer.Tick += OnFrameTick;
            blinkTimer.Tick += OnBlinkTick;
            clickTimer.Tick += OnClickTick;
            hostTimer.Tick += OnHostTick;
            pointerTimer.Tick += OnPointerTick;
            floatTimer.Tick += OnFloatTick;
        }

        private void LoadFrames(string framesDir)
        {
            for (int i = 0; i < FrameNames.Length; i++)
            {
                string name = FrameNames[i];
                string path = Path.Combine(framesDir, name + ".png");
                if (!File.Exists(path))
                {
                    throw new FileNotFoundException("Pet frame not found: " + path);
                }
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                frames[name] = bitmap;
            }
            Logging.Write("frames loaded: " + frames.Count + " from " + framesDir);
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            hwnd = new WindowInteropHelper(this).Handle;
            baseExStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            baseExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, baseExStyle);
            NativeMethods.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                    | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
            currentExStyle = baseExStyle;
            Logging.Write("window ready hwnd=" + hwnd.ToInt64()
                + " hostPid=" + hostPid + " mainPid=" + mainPid + " appProc=" + appProcessName);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            hostTimer.Interval = TimeSpan.FromSeconds(1.0);
            hostTimer.Start();
            pointerTimer.Interval = TimeSpan.FromMilliseconds(30.0);
            pointerTimer.Start();
            EnterIdle();
            if (selfTestClickMs > 0)
            {
                DispatcherTimer selfTestTimer = new DispatcherTimer();
                selfTestTimer.Interval = TimeSpan.FromMilliseconds(selfTestClickMs);
                selfTestTimer.Tick += delegate
                {
                    selfTestTimer.Stop();
                    Logging.Write("self-test double-click");
                    PlayWave();
                    SpawnFloat();
                };
                selfTestTimer.Start();
            }
            if (selfTestSingleClickMs > 0)
            {
                DispatcherTimer selfTestSingleTimer = new DispatcherTimer();
                selfTestSingleTimer.Interval = TimeSpan.FromMilliseconds(selfTestSingleClickMs);
                selfTestSingleTimer.Tick += delegate
                {
                    selfTestSingleTimer.Stop();
                    Logging.Write("self-test single-click");
                    RestoreDshIfMinimized();
                };
                selfTestSingleTimer.Start();
            }
        }

        private void OnClosed(object sender, EventArgs e)
        {
            frameTimer.Stop();
            blinkTimer.Stop();
            clickTimer.Stop();
            hostTimer.Stop();
            pointerTimer.Stop();
            floatTimer.Stop();
            floatClock.Reset();
            if (activeFloat != null)
            {
                stage.Children.Remove(activeFloat);
                activeFloat = null;
                activeFloatTransform = null;
            }
            Logging.Write("pet window closed");
        }

        private void OnHostTick(object sender, EventArgs e)
        {
            bool alive = false;
            try
            {
                Process host = Process.GetProcessById(hostPid);
                alive = !host.HasExited;
                host.Dispose();
            }
            catch
            {
                alive = false;
            }
            if (!alive)
            {
                hostTimer.Stop();
                Logging.Write("host process ended; closing pet");
                Close();
            }
        }

        private void OnFrameTick(object sender, EventArgs e)
        {
            frameTimer.Stop();
            AdvanceSequence();
        }

        private void OnBlinkTick(object sender, EventArgs e)
        {
            blinkTimer.Stop();
            if (mode != PetMode.Idle) return;
            RunSequence(BlinkSequence, delegate
            {
                if (mode == PetMode.Idle)
                {
                    ShowFrame("idle-0");
                    ScheduleBlink();
                }
            });
        }

        private void ShowFrame(string name)
        {
            if (currentFrame == name) return;
            BitmapImage bitmap;
            if (!frames.TryGetValue(name, out bitmap)) return;
            currentFrame = name;
            petImage.Source = bitmap;
        }

        private void ClearFrameTimers()
        {
            frameTimer.Stop();
            blinkTimer.Stop();
            sequence = null;
            sequenceIndex = 0;
            sequenceDone = null;
        }

        private void RunSequence(FrameStep[] steps, Action done)
        {
            ClearFrameTimers();
            sequence = steps;
            sequenceIndex = 0;
            sequenceDone = done;
            AdvanceSequence();
        }

        private void AdvanceSequence()
        {
            if (sequence == null) return;
            if (sequenceIndex >= sequence.Length)
            {
                Action done = sequenceDone;
                sequence = null;
                sequenceDone = null;
                frameTimer.Stop();
                if (done != null) done();
                return;
            }
            FrameStep step = sequence[sequenceIndex];
            sequenceIndex += 1;
            ShowFrame(step.Name);
            frameTimer.Interval = TimeSpan.FromMilliseconds(step.DelayMs);
            frameTimer.Start();
        }

        private void ScheduleBlink()
        {
            blinkTimer.Stop();
            if (mode != PetMode.Idle) return;
            blinkTimer.Interval = TimeSpan.FromMilliseconds(3200.0 + random.Next(0, 2400));
            blinkTimer.Start();
        }

        private void EnterIdle()
        {
            mode = PetMode.Idle;
            ClearFrameTimers();
            ShowFrame("idle-0");
            ScheduleBlink();
        }

        private void PlayWave()
        {
            if (mode == PetMode.Drag || dragging) return;
            if (mode == PetMode.Wave) return;
            mode = PetMode.Wave;
            RunSequence(WaveSequence, delegate
            {
                mode = PetMode.Idle;
                ShowFrame("idle-0");
                ScheduleBlink();
            });
        }

        private void StartDragAnimation()
        {
            mode = PetMode.Drag;
            ClearFrameTimers();
            ShowFrame("jump-13");
        }

        private void StartDropAnimation()
        {
            mode = PetMode.Drop;
            RunSequence(DropSequence, delegate
            {
                mode = PetMode.Idle;
                ShowFrame("idle-0");
                ScheduleBlink();
            });
        }

        private void ClearPendingClick()
        {
            clickTimer.Stop();
            pendingClick = false;
            pendingRestoreHandle = IntPtr.Zero;
            pendingRestoreNeeded = false;
        }

        private void CancelClickSequence()
        {
            ClearPendingClick();
            doubleClickCandidate = false;
        }

        private bool WithinDoubleClickArea()
        {
            NativeMethods.POINT cursor;
            if (!NativeMethods.GetCursorPos(out cursor)) return true;
            int cx = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXDOUBLECLK);
            int cy = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYDOUBLECLK);
            int halfX = cx > 0 ? cx / 2 : 4;
            int halfY = cy > 0 ? cy / 2 : 4;
            if (halfX < 8) halfX = 8;
            if (halfY < 8) halfY = 8;
            return Math.Abs(cursor.X - firstClickX) <= halfX
                && Math.Abs(cursor.Y - firstClickY) <= halfY;
        }

        private Point GetCursorDip()
        {
            NativeMethods.POINT point;
            if (!NativeMethods.GetCursorPos(out point)) return new Point(0.0, 0.0);
            PresentationSource source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                Matrix matrix = source.CompositionTarget.TransformFromDevice;
                return matrix.Transform(new Point(point.X, point.Y));
            }
            return new Point(point.X, point.Y);
        }

        private void OnPetMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (mouseDown) return;
            if (pendingClick)
            {
                ClearPendingClick();
                doubleClickCandidate = WithinDoubleClickArea();
            }
            else
            {
                doubleClickCandidate = false;
            }
            mouseDown = true;
            Point cursor = GetCursorDip();
            drag = new DragInfo
            {
                StartX = cursor.X,
                StartY = cursor.Y,
                StartLeft = Left,
                StartTop = Top,
                Started = false
            };
            try { petImage.CaptureMouse(); } catch { }
            e.Handled = true;
        }

        private void OnWindowMouseMove(object sender, MouseEventArgs e)
        {
            if (!mouseDown || drag == null) return;
            UpdateDrag();
            e.Handled = true;
        }

        private void UpdateDrag()
        {
            if (!mouseDown || drag == null) return;
            Point cursor = GetCursorDip();
            double dx = cursor.X - drag.StartX;
            double dy = cursor.Y - drag.StartY;
            if (!drag.Started)
            {
                if ((dx * dx + dy * dy) < 25.0) return;
                drag.Started = true;
                dragging = true;
                CancelClickSequence();
                StartDragAnimation();
                Logging.Debug("drag started");
            }
            double minLeft = SystemParameters.VirtualScreenLeft;
            double minTop = SystemParameters.VirtualScreenTop;
            double maxLeft = minLeft + SystemParameters.VirtualScreenWidth - Width;
            double maxTop = minTop + SystemParameters.VirtualScreenHeight - Height;
            Left = Clamp(drag.StartLeft + dx, minLeft, maxLeft);
            Top = Clamp(drag.StartTop + dy, minTop, maxTop);
            petTilt.Angle = Clamp(dx * 0.2, -9.0, 9.0);
        }

        private void OnWindowMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (mouseDown && drag != null)
            {
                FinishPointer();
                e.Handled = true;
            }
        }

        private void OnLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (mouseDown && drag != null)
            {
                bool physicalDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
                if (!physicalDown) FinishPointer();
            }
        }

        private void OnDeactivated(object sender, EventArgs e)
        {
            CancelClickSequence();
            if (mouseDown)
            {
                mouseDown = false;
                DragInfo dropped = drag;
                drag = null;
                try { petImage.ReleaseMouseCapture(); } catch { }
                if (dropped != null && dropped.Started)
                {
                    dragging = false;
                    petTilt.Angle = 0.0;
                    StartDropAnimation();
                }
            }
        }

        private void FinishPointer()
        {
            if (!mouseDown) return;
            mouseDown = false;
            DragInfo finished = drag;
            drag = null;
            try { petImage.ReleaseMouseCapture(); } catch { }
            if (finished != null && finished.Started)
            {
                CancelClickSequence();
                dragging = false;
                petTilt.Angle = 0.0;
                StartDropAnimation();
                Logging.Debug("drag ended; landing");
            }
            else
            {
                HandleClick();
            }
        }

        private void HandleClick()
        {
            if (doubleClickCandidate)
            {
                doubleClickCandidate = false;
                // The first click already started the wave. Do not replay it
                // for the second click; a double-click only adds the value.
                Logging.Write("double-click");
                SpawnFloat();
                return;
            }

            // Every completed click gives immediate visual feedback; only the
            // restore is deferred to distinguish a double-click.
            PlayWave();
            Logging.Write("single-click wave");
            pendingClick = true;
            pendingRestoreHandle = NativeMethods.FindMainWindow(mainPid, appProcessName);
            pendingRestoreNeeded = pendingRestoreHandle != IntPtr.Zero
                && (!NativeMethods.IsWindowVisible(pendingRestoreHandle)
                    || NativeMethods.IsIconic(pendingRestoreHandle));
            NativeMethods.POINT cursor;
            if (NativeMethods.GetCursorPos(out cursor))
            {
                firstClickX = cursor.X;
                firstClickY = cursor.Y;
            }
            int threshold = (int)NativeMethods.GetDoubleClickTime();
            if (threshold <= 0) threshold = 500;
            clickTimer.Interval = TimeSpan.FromMilliseconds(threshold);
            clickTimer.Start();
            Logging.Write("single-click wave; restorePending=" + pendingRestoreNeeded
                + " hwnd=" + pendingRestoreHandle.ToInt64());
        }

        private void OnClickTick(object sender, EventArgs e)
        {
            clickTimer.Stop();
            if (!pendingClick) return;
            IntPtr mainWindow = pendingRestoreHandle;
            bool restoreNeeded = pendingRestoreNeeded;
            pendingClick = false;
            pendingRestoreHandle = IntPtr.Zero;
            pendingRestoreNeeded = false;
            doubleClickCandidate = false;
            if (!restoreNeeded || mainWindow == IntPtr.Zero) return;
            if ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0)
            {
                Logging.Write("single-click: restore skipped while mouse button is down");
                return;
            }
            if (!NativeMethods.IsWindow(mainWindow))
            {
                Logging.Write("single-click: DSH window no longer exists");
                return;
            }
            bool visible = NativeMethods.IsWindowVisible(mainWindow);
            bool iconic = NativeMethods.IsIconic(mainWindow);
            if (visible && !iconic)
            {
                Logging.Write("single-click: DSH already visible by restore time hwnd=" + mainWindow.ToInt64());
                return;
            }
            Logging.Write("single-click: restoring DSH hwnd=" + mainWindow.ToInt64()
                + " iconic=" + iconic + " visible=" + visible);
            RestoreMainWindowAndActivate(mainWindow, iconic, visible, "single-click");
        }

        private void RestoreMainWindowAndActivate(IntPtr mainWindow, bool iconic, bool visible, string source)
        {
            // Electron's tray "click" callback is DSH's own route back to the
            // main window. It calls window.show()/focus() in the DSH process,
            // which wakes the renderer and preserves a maximized/full-screen
            // window. Showing the hidden HWND from outside bypasses Electron's
            // internal visibility state and leaves the page unresponsive.
            IntPtr trayHost = NativeMethods.FindTrayHostWindow(mainPid);
            int trayIconId = trayHost == IntPtr.Zero
                ? -1
                : NativeMethods.FindTrayIconId(trayHost);
            if (trayHost == IntPtr.Zero || trayIconId < 0)
            {
                Logging.Write(source + ": DSH tray icon not found hwnd=" + mainWindow.ToInt64()
                    + " iconic=" + iconic + " visible=" + visible
                    + " trayHost=" + trayHost.ToInt64() + " trayIconId=" + trayIconId);
                return;
            }

            IntPtr messageResult;
            IntPtr sent = NativeMethods.SendMessageTimeout(
                trayHost,
                NativeMethods.NotifyIconMessage,
                new IntPtr(trayIconId),
                new IntPtr(NativeMethods.WM_LBUTTONDOWN),
                NativeMethods.SMTO_ABORTIFHUNG,
                2000,
                out messageResult);
            int sendError = Marshal.GetLastWin32Error();
            Logging.Write(source + ": DSH tray click sent hwnd=" + mainWindow.ToInt64()
                + " iconic=" + iconic + " visible=" + visible
                + " trayHost=" + trayHost.ToInt64() + " trayIconId=" + trayIconId
                + " sendResult=" + sent.ToInt64() + " lastError=" + sendError);
            if (sent == IntPtr.Zero)
            {
                Logging.Write(source + ": DSH tray click failed");
                return;
            }

            int checks = 0;
            DispatcherTimer verifyTimer = new DispatcherTimer();
            verifyTimer.Interval = TimeSpan.FromMilliseconds(250.0);
            verifyTimer.Tick += delegate
            {
                verifyTimer.Stop();
                checks++;
                bool visibleAfter = NativeMethods.IsWindowVisible(mainWindow);
                bool iconicAfter = NativeMethods.IsIconic(mainWindow);
                if (visibleAfter && !iconicAfter)
                {
                    bool foreground = NativeMethods.SetForegroundWindow(mainWindow);
                    Logging.Write(source + ": tray restore completed hwnd=" + mainWindow.ToInt64()
                        + " visibleAfter=" + visibleAfter + " iconicAfter=" + iconicAfter
                        + " foreground=" + foreground + " afterMs=" + (checks * 250));
                    return;
                }
                if (checks >= 16)
                {
                    Logging.Write(source + ": tray restore timed out hwnd=" + mainWindow.ToInt64()
                        + " visibleAfter=" + visibleAfter + " iconicAfter=" + iconicAfter
                        + " afterMs=" + (checks * 250));
                    return;
                }
                verifyTimer.Start();
            };
            verifyTimer.Start();
        }

        private void RestoreDshIfMinimized()
        {
            IntPtr mainWindow = NativeMethods.FindMainWindow(mainPid, appProcessName);
            if (mainWindow == IntPtr.Zero)
            {
                Logging.Write("single-click: DSH window not found");
                return;
            }
            bool visible = NativeMethods.IsWindowVisible(mainWindow);
            bool iconic = NativeMethods.IsIconic(mainWindow);
            Logging.Write("single-click check hwnd=" + mainWindow.ToInt64()
                + " visible=" + visible + " iconic=" + iconic);
            if (visible && !iconic)
            {
                Logging.Write("single-click: DSH already visible hwnd=" + mainWindow.ToInt64());
                return;
            }
            RestoreMainWindowAndActivate(mainWindow, iconic, visible, "single-click");
        }

        private void OnPointerTick(object sender, EventArgs e)
        {
            if (!IsLoaded || !IsVisible) return;

            if (mouseDown && drag != null)
            {
                UpdateDrag();
                bool physicalDown = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
                bool wpfDown = Mouse.LeftButton == MouseButtonState.Pressed;
                if (!physicalDown && !wpfDown) FinishPointer();
                return;
            }

            if (dragging || mouseDown) return;
            if (hwnd == IntPtr.Zero) return;

            NativeMethods.POINT cursor;
            if (!NativeMethods.GetCursorPos(out cursor)) return;
            Point local = stage.PointFromScreen(new Point(cursor.X, cursor.Y));
            bool insidePet = local.X >= HitLeft && local.X <= HitRight
                && local.Y >= HitTop && local.Y <= HitBottom;
            SetClickThrough(!insidePet);
        }

        private void SetClickThrough(bool clickThrough)
        {
            if (hwnd == IntPtr.Zero) return;
            int target = baseExStyle | (clickThrough ? NativeMethods.WS_EX_TRANSPARENT : 0);
            if (currentExStyle == target) return;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, target);
            NativeMethods.SetWindowPos(
                hwnd,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER
                    | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_FRAMECHANGED);
            currentExStyle = target;
        }

        private QuoteData ReadQuote()
        {
            try
            {
                using (FileStream stream = new FileStream(
                    quoteFile,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string content = reader.ReadToEnd().Trim();
                    string[] parts = content.Split('|');
                    if (parts.Length >= 3 && parts[0] == "1")
                    {
                        double price;
                        double pct;
                        if (double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out price)
                            && price > 0.0)
                        {
                            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out pct))
                            {
                                pct = 0.0;
                            }
                            return new QuoteData(true, price, pct);
                        }
                    }
                }
            }
            catch
            {
                // Treat a transient cache read failure as unavailable.
            }
            return new QuoteData(false, 0.0, 0.0);
        }

        private void SpawnFloat()
        {
            QuoteData quote = ReadQuote();
            string text = quote.Ok
                ? quote.Price.ToString("0.00", CultureInfo.InvariantCulture)
                : "--";
            Brush brush;
            if (!quote.Ok) brush = new SolidColorBrush(Color.FromRgb(92, 107, 130));
            else if (quote.ChangePct > 0.005) brush = new SolidColorBrush(Color.FromRgb(196, 59, 46));
            else if (quote.ChangePct < -0.005) brush = new SolidColorBrush(Color.FromRgb(13, 116, 85));
            else brush = new SolidColorBrush(Color.FromRgb(139, 90, 12));

            if (activeFloat != null)
            {
                floatTimer.Stop();
                floatClock.Reset();
                stage.Children.Remove(activeFloat);
                activeFloat = null;
                activeFloatTransform = null;
            }

            TextBlock value = new TextBlock();
            value.Text = text;
            value.FontFamily = new FontFamily("Bahnschrift");
            value.FontSize = 18.0;
            value.FontWeight = FontWeights.Bold;
            value.Foreground = brush;
            value.IsHitTestVisible = false;
            value.Effect = new DropShadowEffect
            {
                Color = Colors.White,
                BlurRadius = 4.0,
                ShadowDepth = 0.0,
                Direction = 0.0,
                Opacity = 0.95
            };
            value.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double drift = (random.NextDouble() * 14.0) - 7.0;
            Canvas.SetLeft(value, (WindowWidth / 2.0) - (value.DesiredSize.Width / 2.0) + drift);
            Canvas.SetTop(value, FloatTop);
            stage.Children.Add(value);
            activeFloat = value;

            TranslateTransform translate = new TranslateTransform();
            value.RenderTransform = translate;
            activeFloatTransform = translate;
            value.Opacity = 0.0;
            translate.Y = 9.0;
            floatClock.Restart();
            floatTimer.Interval = TimeSpan.FromMilliseconds(16.0);
            floatTimer.Start();
            Logging.Write("float shown: " + text + " ok=" + quote.Ok);
        }

        private void OnFloatTick(object sender, EventArgs e)
        {
            if (activeFloat == null || activeFloatTransform == null)
            {
                floatTimer.Stop();
                return;
            }
            double t = floatClock.Elapsed.TotalSeconds;
            if (t >= 1.5)
            {
                floatTimer.Stop();
                floatClock.Reset();
                stage.Children.Remove(activeFloat);
                activeFloat = null;
                activeFloatTransform = null;
                return;
            }
            double y;
            double opacity;
            if (t < 0.24)
            {
                double p = Math.Max(0.0, t) / 0.24;
                y = 9.0 - (9.0 * p);
                opacity = p;
            }
            else if (t < 0.63)
            {
                double p = (t - 0.24) / 0.39;
                y = -10.0 * p;
                opacity = 1.0;
            }
            else
            {
                double p = (t - 0.63) / 0.87;
                if (p < 0.0) p = 0.0;
                if (p > 1.0) p = 1.0;
                double eased = p * p * (3.0 - (2.0 * p));
                y = -10.0 - (18.0 * p);
                opacity = 1.0 - eased;
            }
            activeFloatTransform.Y = y;
            activeFloat.Opacity = opacity;
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public static class Program
    {
        private static Dictionary<string, string> ParseArgs(string[] args)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i + 1 < args.Length; i += 2)
            {
                if (args[i].StartsWith("--", StringComparison.Ordinal))
                {
                    map[args[i]] = args[i + 1];
                }
            }
            return map;
        }

        private static string Get(Dictionary<string, string> args, string key, string fallback)
        {
            string value;
            return args.TryGetValue(key, out value) ? value : fallback;
        }

        [STAThread]
        public static int Main(string[] args)
        {
            Dictionary<string, string> map = ParseArgs(args);
            Logging.FilePath = Get(map, "--log-file", null);
            Logging.DebugEnabled = string.Equals(Get(map, "--debug-log", "0"), "1", StringComparison.Ordinal);
            try
            {
                string framesDir = Get(map, "--frames", null);
                string quoteFile = Get(map, "--quote-file", null);
                int hostPid = int.Parse(Get(map, "--host-pid", "0"), CultureInfo.InvariantCulture);
                int mainPid = int.Parse(Get(map, "--main-pid", "0"), CultureInfo.InvariantCulture);
                string appProc = Get(map, "--app-proc", string.Empty);
                int selfTestClickMs = int.Parse(Get(map, "--self-test-double-click", "0"), CultureInfo.InvariantCulture);
                int selfTestSingleClickMs = int.Parse(Get(map, "--self-test-single-click", "0"), CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(framesDir) || string.IsNullOrEmpty(quoteFile)
                    || hostPid <= 0 || mainPid <= 0)
                {
                    throw new ArgumentException("Missing required helper arguments.");
                }
                Logging.Write("pet helper starting hostPid=" + hostPid + " mainPid=" + mainPid);
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Logging.Write("unhandled exception: " + e.ExceptionObject);
                };
                Application app = new Application();
                app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                {
                    Logging.Write("dispatcher exception: " + e.Exception);
                    e.Handled = true;
                };
                PetWindow window = new PetWindow(
                    framesDir,
                    quoteFile,
                    hostPid,
                    mainPid,
                    appProc,
                    selfTestClickMs,
                    selfTestSingleClickMs);
                app.Run(window);
                Logging.Write("pet helper exited");
                return 0;
            }
            catch (Exception error)
            {
                Logging.Write("pet helper failed: " + error);
                return 1;
            }
        }
    }
}
