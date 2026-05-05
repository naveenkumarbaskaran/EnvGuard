using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace EnvGuard
{
    /// <summary>
    /// Validates and populates a configuration class from environment variables.
    /// Properties decorated with <see cref="EnvVarAttribute"/> are read from the environment,
    /// type-converted, and validated. All errors are collected and thrown at once.
    /// </summary>
    public static class EnvGuardValidator
    {
        /// <summary>
        /// Create and validate an instance of <typeparamref name="T"/> from environment variables.
        /// All properties with <see cref="EnvVarAttribute"/> are populated.
        /// Throws <see cref="EnvGuardException"/> if any required variables are missing or malformed.
        /// </summary>
        /// <typeparam name="T">Configuration class with [EnvVar] properties. Must have parameterless constructor.</typeparam>
        /// <returns>Validated, populated configuration instance.</returns>
        /// <exception cref="EnvGuardException">When one or more variables are missing or invalid.</exception>
        public static T Validate<T>() where T : new()
        {
            return Validate<T>(null);
        }

        /// <summary>
        /// Create and validate an instance of <typeparamref name="T"/> from environment variables,
        /// with an optional lookup function override (useful for testing).
        /// </summary>
        /// <typeparam name="T">Configuration class with [EnvVar] properties.</typeparam>
        /// <param name="envLookup">Optional function to resolve env var values. Defaults to Environment.GetEnvironmentVariable.</param>
        /// <returns>Validated, populated configuration instance.</returns>
        public static T Validate<T>(Func<string, string?>? envLookup) where T : new()
        {
            var lookup = envLookup ?? Environment.GetEnvironmentVariable;
            var instance = new T();
            var errors = new List<string>();
            var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in properties)
            {
                var attr = prop.GetCustomAttribute<EnvVarAttribute>();
                if (attr == null)
                    continue;

                var rawValue = lookup(attr.Name);

                // Apply default if not set
                if (string.IsNullOrEmpty(rawValue) && attr.Default != null)
                    rawValue = attr.Default;

                // Check required
                if (string.IsNullOrEmpty(rawValue))
                {
                    if (attr.Required)
                    {
                        var desc = attr.Description != null ? $" ({attr.Description})" : "";
                        errors.Add($"{attr.Name} — Required, not set{desc}");
                    }
                    continue;
                }

                // Type conversion
                var targetType = prop.PropertyType;
                var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

                try
                {
                    var converted = ConvertValue(rawValue, underlyingType);
                    prop.SetValue(instance, converted);
                }
                catch (Exception ex)
                {
                    errors.Add($"{attr.Name} — Cannot parse '{rawValue}' as {underlyingType.Name}: {ex.Message}");
                }
            }

            if (errors.Count > 0)
                throw new EnvGuardException(errors);

            return instance;
        }

        /// <summary>
        /// Validate without creating an instance — just check that all required env vars exist and parse.
        /// Returns a list of error messages (empty = all good).
        /// </summary>
        /// <typeparam name="T">Configuration class with [EnvVar] properties.</typeparam>
        /// <param name="envLookup">Optional function to resolve env var values.</param>
        /// <returns>List of validation error messages.</returns>
        public static IReadOnlyList<string> Check<T>(Func<string, string?>? envLookup = null) where T : new()
        {
            try
            {
                Validate<T>(envLookup);
                return Array.Empty<string>();
            }
            catch (EnvGuardException ex)
            {
                return ex.Errors;
            }
        }

        private static object ConvertValue(string rawValue, Type targetType)
        {
            // String — no conversion needed
            if (targetType == typeof(string))
                return rawValue;

            // Bool — handle common string representations
            if (targetType == typeof(bool))
            {
                var lower = rawValue.Trim().ToLowerInvariant();
                return lower switch
                {
                    "true" or "1" or "yes" or "on" => true,
                    "false" or "0" or "no" or "off" => false,
                    _ => throw new FormatException($"'{rawValue}' is not a valid boolean. Use true/false, 1/0, yes/no, or on/off."),
                };
            }

            // Int
            if (targetType == typeof(int))
                return int.Parse(rawValue, CultureInfo.InvariantCulture);

            // Long
            if (targetType == typeof(long))
                return long.Parse(rawValue, CultureInfo.InvariantCulture);

            // Double
            if (targetType == typeof(double))
                return double.Parse(rawValue, CultureInfo.InvariantCulture);

            // Decimal
            if (targetType == typeof(decimal))
                return decimal.Parse(rawValue, CultureInfo.InvariantCulture);

            // Uri
            if (targetType == typeof(Uri))
                return new Uri(rawValue);

            // TimeSpan — supports "hh:mm:ss" or total seconds as int
            if (targetType == typeof(TimeSpan))
            {
                if (int.TryParse(rawValue, out var seconds))
                    return TimeSpan.FromSeconds(seconds);
                return TimeSpan.Parse(rawValue, CultureInfo.InvariantCulture);
            }

            // Enum
            if (targetType.IsEnum)
            {
                return Enum.Parse(targetType, rawValue, ignoreCase: true);
            }

            // Guid
            if (targetType == typeof(Guid))
                return Guid.Parse(rawValue);

            // Fallback — try Convert.ChangeType
            return Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
        }
    }
}
