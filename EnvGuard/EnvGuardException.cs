using System;
using System.Collections.Generic;

namespace EnvGuard
{
    /// <summary>
    /// Thrown when one or more environment variables fail validation.
    /// Contains a list of all validation errors, enabling fail-fast
    /// with a complete diagnostic at startup.
    /// </summary>
    public class EnvGuardException : Exception
    {
        /// <summary>
        /// Individual validation errors. Each entry describes one failed variable.
        /// </summary>
        public IReadOnlyList<string> Errors { get; }

        /// <summary>
        /// Creates an EnvGuardException with the given validation errors.
        /// </summary>
        public EnvGuardException(IReadOnlyList<string> errors)
            : base(FormatMessage(errors))
        {
            Errors = errors;
        }

        private static string FormatMessage(IReadOnlyList<string> errors)
        {
            var count = errors.Count;
            var noun = count == 1 ? "variable is" : "variables are";
            var lines = string.Join(Environment.NewLine + "  ", errors);
            return $"{count} required environment {noun} missing or invalid:{Environment.NewLine}  {lines}";
        }
    }
}
