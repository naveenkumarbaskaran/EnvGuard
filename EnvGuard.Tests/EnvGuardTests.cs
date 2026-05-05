using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EnvGuard.Tests
{
    // --- Test config classes ---

    public class BasicConfig
    {
        [EnvVar("DATABASE_URL", Required = true)]
        public string DatabaseUrl { get; set; } = "";

        [EnvVar("API_KEY", Required = true, Description = "OpenAI API key")]
        public string ApiKey { get; set; } = "";

        [EnvVar("APP_NAME", Default = "MyApp")]
        public string AppName { get; set; } = "";
    }

    public enum LogLevel { Debug, Information, Warning, Error }

    public class TypedConfig
    {
        [EnvVar("PORT", Default = "8080")]
        public int Port { get; set; }

        [EnvVar("TIMEOUT_SECONDS", Default = "30")]
        public int TimeoutSeconds { get; set; }

        [EnvVar("ENABLE_CACHE", Default = "true")]
        public bool EnableCache { get; set; }

        [EnvVar("LOG_LEVEL", Default = "Information")]
        public LogLevel LogLevel { get; set; }

        [EnvVar("MAX_RETRIES")]
        public int? MaxRetries { get; set; }

        [EnvVar("PI_VALUE", Default = "3.14159")]
        public double PiValue { get; set; }

        [EnvVar("SERVICE_URL", Default = "https://example.com")]
        public Uri ServiceUrl { get; set; } = null!;
    }

    public class MixedConfig
    {
        [EnvVar("REQUIRED_VAR", Required = true)]
        public string RequiredVar { get; set; } = "";

        [EnvVar("OPTIONAL_VAR")]
        public string? OptionalVar { get; set; }

        [EnvVar("DEFAULT_VAR", Default = "fallback")]
        public string DefaultVar { get; set; } = "";
    }

    public class BoolConfig
    {
        [EnvVar("FLAG_TRUE")]
        public bool FlagTrue { get; set; }

        [EnvVar("FLAG_YES")]
        public bool FlagYes { get; set; }

        [EnvVar("FLAG_ONE")]
        public bool FlagOne { get; set; }

        [EnvVar("FLAG_ON")]
        public bool FlagOn { get; set; }
    }

    // --- Tests ---

    public class ValidationTests
    {
        private static Dictionary<string, string> MakeEnv(params (string key, string value)[] vars)
        {
            var dict = new Dictionary<string, string>();
            foreach (var (key, value) in vars)
                dict[key] = value;
            return dict;
        }

        private static Func<string, string?> LookupFrom(Dictionary<string, string> env)
        {
            return name => env.TryGetValue(name, out var val) ? val : null;
        }

        [Fact]
        public void Valid_config_populates_all_properties()
        {
            var env = MakeEnv(
                ("DATABASE_URL", "postgres://localhost/mydb"),
                ("API_KEY", "sk-test-123"));

            var config = EnvGuardValidator.Validate<BasicConfig>(LookupFrom(env));

            Assert.Equal("postgres://localhost/mydb", config.DatabaseUrl);
            Assert.Equal("sk-test-123", config.ApiKey);
            Assert.Equal("MyApp", config.AppName); // default
        }

        [Fact]
        public void Missing_required_throws_with_all_errors()
        {
            var env = MakeEnv(); // empty — both required vars missing

            var ex = Assert.Throws<EnvGuardException>(() =>
                EnvGuardValidator.Validate<BasicConfig>(LookupFrom(env)));

            Assert.Equal(2, ex.Errors.Count);
            Assert.Contains("DATABASE_URL", ex.Errors[0]);
            Assert.Contains("API_KEY", ex.Errors[1]);
            Assert.Contains("OpenAI API key", ex.Errors[1]); // description included
        }

        [Fact]
        public void Default_values_applied_when_not_set()
        {
            var env = MakeEnv(
                ("DATABASE_URL", "x"),
                ("API_KEY", "y"));

            var config = EnvGuardValidator.Validate<BasicConfig>(LookupFrom(env));
            Assert.Equal("MyApp", config.AppName);
        }

        [Fact]
        public void Default_overridden_by_env_value()
        {
            var env = MakeEnv(
                ("DATABASE_URL", "x"),
                ("API_KEY", "y"),
                ("APP_NAME", "CustomApp"));

            var config = EnvGuardValidator.Validate<BasicConfig>(LookupFrom(env));
            Assert.Equal("CustomApp", config.AppName);
        }

        [Fact]
        public void Optional_var_left_null_when_not_set()
        {
            var env = MakeEnv(("REQUIRED_VAR", "present"));

            var config = EnvGuardValidator.Validate<MixedConfig>(LookupFrom(env));
            Assert.Equal("present", config.RequiredVar);
            Assert.Null(config.OptionalVar);
            Assert.Equal("fallback", config.DefaultVar);
        }
    }

    public class TypeCoercionTests
    {
        private static Func<string, string?> LookupFrom(Dictionary<string, string> env)
        {
            return name => env.TryGetValue(name, out var val) ? val : null;
        }

        [Fact]
        public void Parses_int()
        {
            var env = new Dictionary<string, string> { ["PORT"] = "3000" };
            var config = EnvGuardValidator.Validate<TypedConfig>(LookupFrom(env));
            Assert.Equal(3000, config.Port);
        }

        [Fact]
        public void Parses_bool_true_variants()
        {
            var env = new Dictionary<string, string>
            {
                ["FLAG_TRUE"] = "true",
                ["FLAG_YES"] = "yes",
                ["FLAG_ONE"] = "1",
                ["FLAG_ON"] = "on",
            };

            var config = EnvGuardValidator.Validate<BoolConfig>(LookupFrom(env));
            Assert.True(config.FlagTrue);
            Assert.True(config.FlagYes);
            Assert.True(config.FlagOne);
            Assert.True(config.FlagOn);
        }

        [Fact]
        public void Parses_bool_false()
        {
            var env = new Dictionary<string, string>
            {
                ["FLAG_TRUE"] = "false",
                ["FLAG_YES"] = "no",
                ["FLAG_ONE"] = "0",
                ["FLAG_ON"] = "off",
            };

            var config = EnvGuardValidator.Validate<BoolConfig>(LookupFrom(env));
            Assert.False(config.FlagTrue);
            Assert.False(config.FlagYes);
            Assert.False(config.FlagOne);
            Assert.False(config.FlagOn);
        }

        [Fact]
        public void Parses_enum_case_insensitive()
        {
            var env = new Dictionary<string, string> { ["LOG_LEVEL"] = "warning" };
            var config = EnvGuardValidator.Validate<TypedConfig>(LookupFrom(env));
            Assert.Equal(LogLevel.Warning, config.LogLevel);
        }

        [Fact]
        public void Parses_double()
        {
            var env = new Dictionary<string, string> { ["PI_VALUE"] = "2.71828" };
            var config = EnvGuardValidator.Validate<TypedConfig>(LookupFrom(env));
            Assert.Equal(2.71828, config.PiValue, precision: 5);
        }

        [Fact]
        public void Parses_uri()
        {
            var env = new Dictionary<string, string> { ["SERVICE_URL"] = "https://api.example.com/v2" };
            var config = EnvGuardValidator.Validate<TypedConfig>(LookupFrom(env));
            Assert.Equal(new Uri("https://api.example.com/v2"), config.ServiceUrl);
        }

        [Fact]
        public void Invalid_int_reports_error()
        {
            var env = new Dictionary<string, string> { ["PORT"] = "not_a_number" };
            var ex = Assert.Throws<EnvGuardException>(() =>
                EnvGuardValidator.Validate<TypedConfig>(LookupFrom(env)));

            Assert.Single(ex.Errors);
            Assert.Contains("PORT", ex.Errors[0]);
            Assert.Contains("not_a_number", ex.Errors[0]);
        }

        [Fact]
        public void Invalid_bool_reports_error()
        {
            var env = new Dictionary<string, string> { ["FLAG_TRUE"] = "maybe" };
            var ex = Assert.Throws<EnvGuardException>(() =>
                EnvGuardValidator.Validate<BoolConfig>(LookupFrom(env)));

            Assert.Single(ex.Errors);
            Assert.Contains("FLAG_TRUE", ex.Errors[0]);
        }
    }

    public class CheckTests
    {
        [Fact]
        public void Check_returns_empty_when_valid()
        {
            var env = new Dictionary<string, string>
            {
                ["DATABASE_URL"] = "x",
                ["API_KEY"] = "y"
            };

            var errors = EnvGuardValidator.Check<BasicConfig>(
                name => env.TryGetValue(name, out var val) ? val : null);
            Assert.Empty(errors);
        }

        [Fact]
        public void Check_returns_errors_without_throwing()
        {
            var errors = EnvGuardValidator.Check<BasicConfig>(
                _ => null);
            Assert.Equal(2, errors.Count);
        }
    }

    public class DiTests
    {
        [Fact]
        public void AddEnvGuard_registers_singleton()
        {
            var env = new Dictionary<string, string>
            {
                ["DATABASE_URL"] = "pg://db",
                ["API_KEY"] = "key123"
            };

            var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            services.AddEnvGuard<BasicConfig>(
                name => env.TryGetValue(name, out var val) ? val : null);

            var provider = services.BuildServiceProvider();
            var config = provider.GetRequiredService<BasicConfig>();

            Assert.Equal("pg://db", config.DatabaseUrl);
            Assert.Equal("key123", config.ApiKey);

            // Verify singleton
            var config2 = provider.GetRequiredService<BasicConfig>();
            Assert.Same(config, config2);
        }
    }
}
