using System;
using System.Collections.Generic;
using System.Reflection;
using FzLib.Application;
using Xunit;

namespace FzLib.Tests.Application
{
    [Collection(ApplicationGlobalStateCollection.Name)]
    public class UnhandledExceptionCatcherTests
    {
        [Fact]
        public void Catch_And_Finally_Should_Return_The_Same_Builder()
        {
            var builder = UnhandledExceptionCatcher.WithCatcher(() => { });

            Assert.NotNull(builder);
            Assert.Same(builder, builder.Catch((_, _) => { }));
            Assert.Same(builder, builder.Finally(() => { }));
        }

        [Fact]
        public void Run_When_Action_Throws_Should_Catch_As_UI_Source_Then_Invoke_Finally_Without_Rethrowing()
        {
            var order = new List<string>();
            var thrown = new InvalidOperationException("测试异常");
            Exception caughtException = null;
            UnhandledExceptionCatcher.ExceptionSource caughtSource = default;
            int catchCount = 0;
            int finallyCount = 0;

            var builder = UnhandledExceptionCatcher
                .WithCatcher(() =>
                {
                    order.Add("action");
                    throw thrown;
                })
                .Catch((exception, source) =>
                {
                    order.Add("catch");
                    catchCount++;
                    caughtException = exception;
                    caughtSource = source;
                })
                .Finally(() =>
                {
                    order.Add("finally");
                    finallyCount++;
                });

            Exception runException = Record.Exception(builder.Run);

            Assert.Null(runException);
            Assert.Equal(new[] { "action", "catch", "finally" }, order);
            Assert.Equal(1, catchCount);
            Assert.Same(thrown, caughtException);
            Assert.Equal(UnhandledExceptionCatcher.ExceptionSource.UI, caughtSource);
            Assert.Equal(1, finallyCount);
        }

        [Fact]
        public void Run_When_Action_Succeeds_Should_Invoke_Finally_Without_Invoking_Catch()
        {
            int actionCount = 0;
            int catchCount = 0;
            int finallyCount = 0;

            UnhandledExceptionCatcher
                .WithCatcher(() => actionCount++)
                .Catch((_, _) => catchCount++)
                .Finally(() => finallyCount++)
                .Run();

            Assert.Equal(1, actionCount);
            Assert.Equal(0, catchCount);
            Assert.Equal(1, finallyCount);
        }

        [Fact]
        public void Run_Should_Unregister_Global_Exception_Handlers_After_Completion()
        {
            FieldInfo field = typeof(TaskScheduler).GetField(
                "UnobservedTaskException",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);

            int GetHandlerCount()
            {
                Delegate handler = field.GetValue(null) as Delegate;
                return handler?.GetInvocationList().Length ?? 0;
            }

            int before = GetHandlerCount();
            for (int i = 0; i < 2; i++)
            {
                UnhandledExceptionCatcher
                    .WithCatcher(() => { })
                    .Catch((_, _) => { })
                    .Finally(() => { })
                    .Run();
            }

            Assert.Equal(before, GetHandlerCount());
        }
    }
}
