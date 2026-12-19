using System;
using FzLib.Application;
using Xunit;

namespace FzLib.Tests.Application
{
    public class IdentityProviderTests
    {
        [Fact]
        public void GetMachineId_Should_Return_NonEmpty_UpperHex_And_Be_Deterministic()
        {
            string first = IdentityProvider.GetMachineId();
            string second = IdentityProvider.GetMachineId();

            Assert.False(string.IsNullOrWhiteSpace(first));
            Assert.Matches("^[0-9A-F]{64}$", first);
            Assert.Equal(first, second);
        }

        [Fact]
        public void GetUserId_Should_Return_NonEmpty_Value_And_Be_Deterministic()
        {
            string first = IdentityProvider.GetUserId();
            string second = IdentityProvider.GetUserId();

            Assert.False(string.IsNullOrWhiteSpace(first));
            Assert.Equal(first, second);

            if (OperatingSystem.IsWindows())
            {
                Assert.EndsWith(":" + Environment.UserName, first);
            }
        }

        [Fact]
        public void GetCombinedId_Should_Return_NonEmpty_UpperHex_And_Be_Deterministic()
        {
            string first = IdentityProvider.GetCombinedId();
            string second = IdentityProvider.GetCombinedId();

            Assert.False(string.IsNullOrWhiteSpace(first));
            Assert.Matches("^[0-9A-F]{64}$", first);
            Assert.Equal(first, second);
        }

        [Fact]
        public void GetCombinedId_Should_Differ_From_MachineId_And_UserId()
        {
            string combined = IdentityProvider.GetCombinedId();

            Assert.NotEqual(IdentityProvider.GetMachineId(), combined);
            Assert.NotEqual(IdentityProvider.GetUserId(), combined);
        }
    }
}
