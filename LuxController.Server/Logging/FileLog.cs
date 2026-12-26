// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Web.Hosting;

namespace LuxController.Server.Logging;

/// <summary>
/// The log of the server in its file, beside the standard output
/// </summary>
/// <param name="file">The file</param>
public sealed class FileLog(LogFile file) : ILoggerProvider
{
    #region Fields

    /// <summary>
    /// Guards the writes to the file
    /// </summary>
    private readonly Lock _lock = new Lock();

    #endregion

    #region Public methods

    /// <inheritdoc/>
    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    /// <summary>
    /// The log outlives the host, to report its failures: the file closes with the process
    /// </summary>
    public void Dispose()
    {
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Writes a line
    /// </summary>
    /// <param name="line">The line</param>
    private void Write(string line)
    {
        lock (this._lock)
        {
            file.WriteLine(line);
        }
    }

    #endregion

    #region Nested classes

    /// <summary>
    /// The logger of a category
    /// </summary>
    /// <param name="log">The log it writes to</param>
    /// <param name="category">The category</param>
    private sealed class Logger(FileLog log, string category) : ILogger
    {
        #region Public methods

        /// <inheritdoc/>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc/>
        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        /// <inheritdoc/>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            string level = logLevel switch
            {
                LogLevel.Information => "Info",
                LogLevel.Warning => "Warn",
                _ => logLevel.ToString(),
            };
            string message = formatter(state, exception);
            log.Write(LogFile.Line(DateTimeOffset.UtcNow, level, category, exception is null ? message : $"{message} {exception}"));
        }

        #endregion
    }

    #endregion
}
