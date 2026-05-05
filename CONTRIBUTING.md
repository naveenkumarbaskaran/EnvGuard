# Contributing to EnvGuard

Thanks for your interest in contributing! Here's how to get started.

## Development Setup

```bash
git clone https://github.com/naveenkumarbaskaran/EnvGuard.git
cd EnvGuard
dotnet restore
dotnet build
```

## Running Tests

```bash
dotnet test
```

All tests should pass. Tests cover validation, type coercion, defaults, error aggregation, and DI registration.

## Making Changes

1. Fork the repo and create a feature branch from `main`
2. Make your changes with clear, descriptive commits
3. Add or update tests for any new functionality
4. Ensure all tests pass: `dotnet test`
5. Open a pull request against `main`

## Commit Messages

Follow [Conventional Commits](https://www.conventionalcommits.org/):

- `feat: add DateTimeOffset type coercion`
- `fix: handle empty string vs null for required vars`
- `test: add edge cases for TimeSpan parsing`
- `docs: update README with new type support`

## Architecture Overview

```
[EnvVar("NAME")] attributes → EnvGuardValidator.Validate<T>() → Validated config instance
```

### Key Classes

- `EnvVarAttribute` — Marks properties with env var name, required flag, default value
- `EnvGuardValidator` — Core validation engine (reflection-based, type conversion)
- `EnvGuardException` — Aggregated error reporting (all missing vars at once)
- `ServiceCollectionExtensions` — `AddEnvGuard<T>()` for ASP.NET Core DI

## Adding New Type Support

1. Add a new branch in `EnvGuardValidator.ConvertValue()`
2. Add tests in `EnvGuard.Tests/EnvGuardTests.cs` → `TypeCoercionTests`
3. Update README type table

## Reporting Issues

- Use GitHub Issues with a clear title and reproduction steps
- Include your .NET version and target framework
- Include config class definition and error output

## License

By contributing, you agree that your contributions will be licensed under the MIT License.
