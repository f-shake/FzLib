using System;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace FzLib.Application
{
    public static class UnhandledExceptionCatcher
    {
        public enum ExceptionSource
        {
            Task,
            Thread,
            UI,
        }

        class UnhandledExceptionEventArgs(Exception exception, ExceptionSource source) : EventArgs
        {
            public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
            public ExceptionSource Source { get; } = source;
        }

        public class ExceptionCatcherBuilder
        {
            private readonly Action action;
            private Action<Exception, ExceptionSource> catchHandler;
            private Action finallyHandler;

            private readonly UnhandledExceptionRegistrar registrar = new();

            internal ExceptionCatcherBuilder(Action action)
            {
                this.action = action;
            }

            public ExceptionCatcherBuilder Catch(Action<Exception, ExceptionSource> handler)
            {
                catchHandler = handler;
                return this;
            }

            public ExceptionCatcherBuilder Finally(Action handler)
            {
                finallyHandler = handler;
                return this;
            }

            public void Run()
            {
                if (Debugger.IsAttached)
                {
                    // 调试时让异常继续交给调试器，但仍执行Finally以保持清理行为。
                    try
                    {
                        action?.Invoke();
                    }
                    finally
                    {
                        finallyHandler?.Invoke();
                    }
                    return;
                }

                EventHandler<UnhandledExceptionEventArgs> caughtHandler =
                    (s, e) => catchHandler?.Invoke(e.Exception, e.Source);
                registrar.UnhandledExceptionCaught += caughtHandler;
                try
                {
                    registrar.RegisterTaskCatcher();
                    registrar.RegisterThreadsCatcher();

                    try
                    {
                        action?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        catchHandler?.Invoke(ex, ExceptionSource.UI);
                    }
                    finally
                    {
                        finallyHandler?.Invoke();
                    }
                }
                finally
                {
                    registrar.Unregister();
                    registrar.UnhandledExceptionCaught -= caughtHandler;
                }
            }
        }

        class UnhandledExceptionRegistrar
        {
            private EventHandler<UnobservedTaskExceptionEventArgs> taskHandler;
            private UnhandledExceptionEventHandler threadHandler;

            public event EventHandler<UnhandledExceptionEventArgs> UnhandledExceptionCaught;

            public void RegisterTaskCatcher()
            {
                taskHandler = (s, e) =>
                {
                    if (e.Exception.InnerException is SocketException)
                    {
                        //来自TcpSingleInstanceHelper的异常，不处理
                        return;
                    }
                    if (!e.Observed)
                    {
                        RaiseEvent(s, e.Exception.InnerException ?? e.Exception, ExceptionSource.Task);
                        try
                        {
                            e.SetObserved();
                        }
                        catch
                        {
                        }
                    }
                };
                TaskScheduler.UnobservedTaskException += taskHandler;
            }

            public void RegisterThreadsCatcher()
            {
                threadHandler = (s, e) =>
                {
                    RaiseEvent(s, e.ExceptionObject as Exception ?? new Exception("未知异常"),
                        ExceptionSource.Thread);
                };
                AppDomain.CurrentDomain.UnhandledException += threadHandler;
            }

            public void Unregister()
            {
                if (taskHandler != null)
                {
                    TaskScheduler.UnobservedTaskException -= taskHandler;
                    taskHandler = null;
                }
                if (threadHandler != null)
                {
                    AppDomain.CurrentDomain.UnhandledException -= threadHandler;
                    threadHandler = null;
                }
            }

            private void RaiseEvent(object sender, Exception exception, ExceptionSource source)
            {
                var args = new UnhandledExceptionEventArgs(exception, source);
                UnhandledExceptionCaught?.Invoke(sender, args);
            }
        }

        public static ExceptionCatcherBuilder WithCatcher(Action action)
        {
            return new ExceptionCatcherBuilder(action);
        }
    }
}
