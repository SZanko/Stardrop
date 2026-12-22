using Stardrop.Tests.Infrastructure;
using Stardrop.Utilities;
using System;
using System.Linq;
using Xunit;

namespace Stardrop.Tests
{
    /// <summary>
    /// Pins the SimpleObscure round trip. Only a fixed fake key and IV declared here are used; a stored key is never read.
    /// </summary>
    [Trait(Traits.Category, Traits.Unit)]
    public class SimpleObscureTests
    {
        private static readonly byte[] _key = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
        private static readonly byte[] _iv = Enumerable.Range(100, 16).Select(value => (byte)value).ToArray();

        [Theory]
        [InlineData("fixture-api-key")]
        [InlineData("x")]
        [InlineData("0123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789")]
        public void EncryptThenDecrypt_FixedKeyAndIv_RoundTrips(string plainText)
        {
            var cipher = SimpleObscure.Encrypt(plainText, _key, _iv);

            Assert.Equal(plainText, SimpleObscure.Decrypt(cipher, _key, _iv));
        }

        [Fact]
        public void Encrypt_SameInputKeyAndIv_IsDeterministicAndBlockAligned()
        {
            var first = SimpleObscure.Encrypt("fixture-api-key", _key, _iv);
            var second = SimpleObscure.Encrypt("fixture-api-key", _key, _iv);

            Assert.Equal(first, second);
            Assert.Equal(0, first.Length % 16);
        }

        // PIN: observed on the first run, an empty string encrypts to a block of padding and round-trips back to empty.
        [Fact]
        public void Encrypt_EmptyString()
        {
            var cipher = SimpleObscure.Encrypt(string.Empty, _key, _iv);

            Assert.Equal(string.Empty, SimpleObscure.Decrypt(cipher, _key, _iv));
        }
    }
}
