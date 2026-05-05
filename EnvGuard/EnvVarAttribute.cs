using System;

namespace EnvGuard
{
    /// <summary>
    /// Marks a property as bound to an environment variable.
    /// The property will be populated and validated at startup when using
    /// <c>EnvGuardValidator.Validate&lt;T&gt;()</c> or <c>AddEnvGuard&lt;T&gt;()</c>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class EnvVarAttribute : Attribute
    {
        /// <summary>
        /// The name of the environment variable to read.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Whether this environment variable is required.
        /// If true and the variable is not set, validation fails.
        /// Default: false.
        /// </summary>
        public bool Required { get; set; }

        /// <summary>
        /// Default value to use when the environment variable is not set.
        /// Applied before type conversion.
        /// </summary>
        public string? Default { get; set; }

        /// <summary>
        /// Optional description for error messages.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Creates a new EnvVar binding.
        /// </summary>
        /// <param name="name">The environment variable name (e.g., "DATABASE_URL").</param>
        public EnvVarAttribute(string name)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }
    }
}
