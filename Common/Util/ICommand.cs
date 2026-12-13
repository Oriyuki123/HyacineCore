namespace HyacineCore.Server.Util
{
    public static class IConsole
    {
        public const string PrefixContent = "[HyacineCore]> "; // "[HyacineCore]> "; Before execute command
        private const string PromptColor = "\u001b[38;2;244;169;189m";
        private const string RedColor = "\u001b[38;2;255;0;0m";
        private const string ResetColor = "\u001b[0m";

        // coloured prefix
        public static string Prefix => $"{(IsCommandValid ? PromptColor : RedColor)}{PrefixContent}{ResetColor}";

        public static bool IsCommandValid { get; private set; } = true;
        private const int HistoryMaxCount = 10;

        public static List<char> Input { get; set; } = [];
        private static int CursorIndex { get; set; }
        private static readonly List<string> InputHistory = [];
        private static int HistoryIndex = -1;

        public static event Action<string>? OnConsoleExcuteCommand;

        #region Terminal capability detection

        private static bool? _consoleAvailable;
        private static bool? _simpleConsole;

        /// <summary>
        ///     No usable interactive console at all (stdin/stdout redirected, service, nohup ...).
        ///     Never probes cursor position: on Termux every probe waits for a report the terminal
        ///     never sends, which stalls the caller for seconds.
        /// </summary>
        public static bool IsConsoleAvailable
        {
            get
            {
                if (_consoleAvailable is { } cached) return cached;

                try
                {
                    if (Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected)
                        return (_consoleAvailable = false) ?? false;

                    _ = Environment.UserInteractive;
                    return (_consoleAvailable = true) ?? false;
                }
                catch
                {
                    return (_consoleAvailable = false) ?? false;
                }
            }
        }

        /// <summary>
        ///     True when the in-place line editor must not be used.
        ///     <para>
        ///         The editor redraws the input line after every log message through
        ///         <see cref="Console.GetCursorPosition" /> / <see cref="Console.SetCursorPosition" />.
        ///         On Unix those are implemented as an "ESC[6n" query plus a blocking read of the reply
        ///         from stdin. Termux (and proot on Android) do not answer that query, so the logger -
        ///         while holding the global log lock - blocks until the user presses Enter. That is the
        ///         whole "must keep pressing Enter" symptom.
        ///     </para>
        ///     In this mode the editor is disabled completely and input is read line by line.
        ///     Override with <c>DANHENG_CONSOLE_MODE=simple</c> or <c>DANHENG_CONSOLE_MODE=rich</c>.
        /// </summary>
        public static bool IsSimpleConsole
        {
            get
            {
                if (_simpleConsole is { } cached) return cached;

                var mode = Environment.GetEnvironmentVariable("DANHENG_CONSOLE_MODE")?.Trim().ToLowerInvariant();
                if (mode is "simple" or "line" or "plain") return (_simpleConsole = true) ?? false;
                if (mode is "rich" or "fancy" or "editor") return (_simpleConsole = false) ?? false;

                try
                {
                    // No console (redirected / background): nothing to redraw anyway.
                    if (!IsConsoleAvailable) return (_simpleConsole = true) ?? false;

                    // Termux
                    if (Environment.GetEnvironmentVariable("TERMUX_VERSION") != null) return (_simpleConsole = true) ?? false;
                    var prefix = Environment.GetEnvironmentVariable("PREFIX");
                    if (prefix != null && prefix.Contains("com.termux", StringComparison.Ordinal)) return (_simpleConsole = true) ?? false;

                    // proot / proot-distro on Android
                    if (Environment.GetEnvironmentVariable("PROOT_TMP_DIR") != null) return (_simpleConsole = true) ?? false;
                    if (Environment.GetEnvironmentVariable("PROOT_L2S_DIR") != null) return (_simpleConsole = true) ?? false;

                    // Android userland: either the bionic linker path or an Android kernel string.
                    if (Environment.GetEnvironmentVariable("ANDROID_ROOT") != null) return (_simpleConsole = true) ?? false;
                    if (File.Exists("/system/build.prop") || File.Exists("/system/bin/linker64"))
                        return (_simpleConsole = true) ?? false;
                    if (IsAndroidKernel()) return (_simpleConsole = true) ?? false;

                    // Dumb / unknown terminals cannot do cursor addressing.
                    var term = Environment.GetEnvironmentVariable("TERM");
                    if (string.IsNullOrEmpty(term) || term is "dumb" or "unknown") return (_simpleConsole = true) ?? false;
                }
                catch
                {
                    return (_simpleConsole = true) ?? false;
                }

                return (_simpleConsole = false) ?? false;
            }
        }

        private static bool IsAndroidKernel()
        {
            try
            {
                if (!File.Exists("/proc/version")) return false;
                var version = File.ReadAllText("/proc/version");
                return version.Contains("android", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static int GetBufferWidth()
        {
            try
            {
                return Console.BufferWidth;
            }
            catch
            {
                return 0;
            }
        }

        private static (int left, int top) SafeGetCursorPosition()
        {
            try
            {
                return Console.GetCursorPosition();
            }
            catch
            {
                return (0, 0);
            }
        }

        private static bool TrySetCursor(int left, int top)
        {
            try
            {
                Console.SetCursorPosition(Math.Max(0, left), Math.Max(0, top));
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        public static void InitConsole()
        {
            if (!IsConsoleAvailable || IsSimpleConsole) return;
            try { Console.Title = "HyacineCore Console"; } catch { }
        }

        public static int GetWidth(string str)
            => str.ToCharArray().Sum(EastAsianWidth.GetLength);

        public static void RedrawInput(List<char> input, bool hasPrefix = true)
            => RedrawInput(new string([.. input]), hasPrefix);

        public static void RedrawInput(string input, bool hasPrefix = true)
        {
            // Simple console: never touch the cursor. This is what removes the Enter-pressing loop.
            if (IsSimpleConsole) return;
            if (!IsConsoleAvailable) return;

            // check validity
            UpdateCommandValidity(input);

            var length = GetWidth(input);
            if (hasPrefix)
            {
                input = Prefix + input;
                length += GetWidth(PrefixContent);
            }

            var (left, _) = SafeGetCursorPosition();
            if (left > 0) TrySetCursor(0, Console.CursorTop);

            var bufferWidth = GetBufferWidth();
            var padding = bufferWidth > 0 ? bufferWidth - length : 0;
            if (padding < 0) padding = 0; // narrow terminal: never new string(' ', negative)
            Console.Write(input + new string(' ', padding));

            // Prevent crash on narrow screens (Termux) when text wraps
            if (bufferWidth > 0 && length < bufferWidth)
            {
                TrySetCursor(length, Console.CursorTop);
            }

            CursorIndex = length - GetWidth(PrefixContent);
        }

        // check validity and update
        private static void UpdateCommandValidity(string input)
        {
            IsCommandValid = CheckCommandValid(input);
        }

        #region Handlers

        public static void HandleEnter()
        {
            var input = new string([.. Input]);
            if (string.IsNullOrWhiteSpace(input)) return;

            // New line
            Console.WriteLine();
            Input = [];
            CursorIndex = 0;
            if (InputHistory.Count >= HistoryMaxCount)
                InputHistory.RemoveAt(0);
            InputHistory.Add(input);
            HistoryIndex = InputHistory.Count;

            // Handle command
            if (input.StartsWith('/')) input = input[1..].Trim();
            OnConsoleExcuteCommand?.Invoke(input);

            // reset
            IsCommandValid = true;
        }

        public static void HandleBackspace()
        {
            if (CursorIndex <= 0 || Input.Count == 0) return;
            CursorIndex = Math.Min(CursorIndex, Input.Count - 1);
            var targetWidth = GetWidth(Input[CursorIndex].ToString());
            Input.RemoveAt(CursorIndex);

            var (left, _) = SafeGetCursorPosition();
            if (!TrySetCursor(left - targetWidth, Console.CursorTop)) return;
            var remain = new string([.. Input.Skip(CursorIndex)]);
            Console.Write(remain + new string(' ', targetWidth));
            TrySetCursor(left - targetWidth, Console.CursorTop);

            // update
            var prev = IsCommandValid;
            UpdateCommandValidity(new string([.. Input]));

            if (IsCommandValid != prev)
            {
                RedrawInput(Input);
            }
        }

        public static void HandleUpArrow()
        {
            if (InputHistory.Count == 0) return;
            if (HistoryIndex <= 0) return;

            HistoryIndex--;
            var history = InputHistory[HistoryIndex];
            Input = [.. history];
            CursorIndex = Input.Count;

            // update
            UpdateCommandValidity(history);
            RedrawInput(Input);
        }

        public static void HandleDownArrow()
        {
            if (HistoryIndex >= InputHistory.Count) return;

            HistoryIndex++;
            if (HistoryIndex >= InputHistory.Count)
            {
                HistoryIndex = InputHistory.Count;
                Input = [];
                CursorIndex = 0;
                IsCommandValid = true;
            }
            else
            {
                var history = InputHistory[HistoryIndex];
                Input = [.. history];
                CursorIndex = Input.Count;
                // update
                UpdateCommandValidity(history);
            }
            RedrawInput(Input);
        }

        public static void HandleLeftArrow()
        {
            if (CursorIndex <= 0 || Input.Count == 0) return;

            var (left, top) = SafeGetCursorPosition();
            CursorIndex--;
            TrySetCursor(left - GetWidth(Input[CursorIndex].ToString()), top);
        }

        public static void HandleRightArrow()
        {
            if (Input.Count == 0 || CursorIndex < 0 || CursorIndex >= Input.Count) return;

            var (left, top) = SafeGetCursorPosition();
            CursorIndex++;
            TrySetCursor(left + GetWidth(Input[CursorIndex - 1].ToString()), top);
        }

        public static void HandleInput(ConsoleKeyInfo keyInfo)
        {
            if (char.IsControl(keyInfo.KeyChar)) return;
            var bufferWidth = GetBufferWidth();
            var newWidth = GetWidth(new string([.. Input])) + GetWidth(keyInfo.KeyChar.ToString());
            if (bufferWidth > 0 && newWidth >= bufferWidth - GetWidth(PrefixContent)) return;
            HandleInput(keyInfo.KeyChar);
        }

        public static void HandleInput(char keyChar)
        {
            CursorIndex = Math.Clamp(CursorIndex, 0, Input.Count);
            Input.Insert(CursorIndex, keyChar);
            CursorIndex++;

            var (left, _) = SafeGetCursorPosition();
            var bufferWidth = GetBufferWidth();
            var newCursor = left + GetWidth(keyChar.ToString());
            if (bufferWidth > 0)
            {
                if (newCursor > bufferWidth - 1) newCursor = bufferWidth - 1;
            }
            else
            {
                newCursor = left;
            }

            Console.Write(new string([.. Input.Skip(CursorIndex - 1)]));
            TrySetCursor(newCursor, Console.CursorTop);

            // update
            var prev = IsCommandValid;
            UpdateCommandValidity(new string([.. Input]));

            if (IsCommandValid != prev)
            {
                RedrawInput(Input);
            }
        }

        #endregion

        public static string ListenConsole()
        {
            if (!IsSimpleConsole) return ListenConsoleRich();
            return ListenConsoleSimple();
        }

        /// <summary>
        ///     Original single-key editor loop. Only used on real terminals.
        /// </summary>
        private static string ListenConsoleRich()
        {
            if (!IsConsoleAvailable) return string.Empty;

            while (true)
            {
                ConsoleKeyInfo keyInfo;
                try
                {
                    keyInfo = Console.ReadKey(true);
                }
                catch (InvalidOperationException)
                {
                    // stdin is not a real console (piped, closed, or a Termux quirk): degrade.
                    return ListenConsoleSimple();
                }
                catch (Exception)
                {
                    return ListenConsoleSimple();
                }

                try
                {
                    switch (keyInfo.Key)
                    {
                        case ConsoleKey.Enter:
                            HandleEnter();
                            break;
                        case ConsoleKey.Backspace:
                            HandleBackspace();
                            break;
                        case ConsoleKey.LeftArrow:
                            HandleLeftArrow();
                            break;
                        case ConsoleKey.RightArrow:
                            HandleRightArrow();
                            break;
                        case ConsoleKey.UpArrow:
                            HandleUpArrow();
                            break;
                        case ConsoleKey.DownArrow:
                            HandleDownArrow();
                            break;
                        default:
                            HandleInput(keyInfo);
                            break;
                    }
                }
                catch (Exception)
                {
                    // A broken redraw must not take the server down.
                }
            }
        }

        /// <summary>
        ///     Line based fallback: no cursor control, no single key reads. Enter just submits one
        ///     command line; the server keeps running without any keyboard traffic.
        /// </summary>
        public static string ListenConsoleSimple()
        {
            if (!IsConsoleAvailable) return string.Empty;

            while (true)
            {
                string? line;
                try
                {
                    line = Console.ReadLine();
                }
                catch (InvalidOperationException)
                {
                    // stdin not readable at all (background / closed): stay alive, do not spin.
                    Thread.Sleep(Timeout.Infinite);
                    return string.Empty;
                }
                catch (Exception)
                {
                    Thread.Sleep(200);
                    continue;
                }

                if (line == null)
                {
                    // EOF: keep the process (and the game server) alive without burning CPU.
                    Thread.Sleep(Timeout.Infinite);
                    return string.Empty;
                }

                line = line.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith('/')) line = line[1..].Trim();
                if (line.Length == 0) continue;

                try
                {
                    OnConsoleExcuteCommand?.Invoke(line);
                }
                catch (Exception e)
                {
                    try { Console.WriteLine("Command failed: " + e.Message); } catch { }
                }
            }
        }

        private static bool CheckCommandValid(string input)
        {
            if (string.IsNullOrEmpty(input))
                return true;

            var invalidChars = new[] { '@', '#', '$', '%', '&', '*' };
            return !invalidChars.Any(c => input.Contains(c));
        }
    }

    internal static class EastAsianWidth
    {
        public static int GetLength(char c)
        {
            return c <= 0x7F ? 1 : 2;
        }
    }
}