using System;

namespace Stardrop.Tests.Infrastructure
{
    internal sealed class UnsafePathException : Exception
    {
        public UnsafePathException(string message) : base(message)
        {
        }
    }
}
