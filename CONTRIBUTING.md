# Contributing to Pulse

Thank you for your interest in contributing to Pulse! This document provides guidelines and instructions for contributing.

## Getting Started

### Prerequisites

- .NET 8 SDK
- Git
- Windows (for production testing with native MT4 DLL)
- Mac/Linux (for development using mock implementation)

### Development Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/pulse.git
   cd pulse
   ```

2. **Restore dependencies**
   ```bash
   dotnet restore
   ```

3. **Build the solution**
   ```bash
   dotnet build
   ```

4. **Run tests**
   ```bash
   dotnet test
   ```

5. **Run the application**
   ```bash
   dotnet run --project src/Pulse.Api
   ```

## Development Guidelines

### Code Style

- Follow C# coding conventions and style guidelines
- Use meaningful variable and method names
- Add XML documentation comments for public APIs
- Keep methods focused and single-purpose
- Use `async`/`await` for asynchronous operations

### Architecture

- **Pulse.Abstractions**: Interfaces, models, DTOs, and configuration contracts
- **Pulse.Core**: Core business logic, MT4 connection management, pump event processing
- **Pulse.Services**: Business services implementing service interfaces
- **Pulse.MT4Api**: P/Invoke layer for native MT4 Manager API
- **Pulse.MT4Api.Mock**: Mock implementation for cross-platform development
- **Pulse.Api**: Web API layer

### Cross-Platform Development

- On **Windows**: Uses native `MT4ManagerAPI.dll` for full MT4 integration
- On **Mac/Linux**: Uses `MT4ManagerMock` for development and testing

### Testing

- Write unit tests for new features
- Ensure all tests pass before submitting a pull request
- Test on both Windows (native) and Mac/Linux (mock) when possible
- Use descriptive test names that explain what is being tested

### Error Handling

- Use appropriate exception types (`ArgumentNullException`, `InvalidOperationException`, etc.)
- Log errors with structured logging (Serilog)
- Include correlation IDs for tracing requests

## Pull Request Process

1. **Create a feature branch**
   ```bash
   git checkout -b feature/your-feature-name
   ```

2. **Make your changes**
   - Write clean, maintainable code
   - Add tests for new functionality
   - Update documentation if needed

3. **Commit your changes**
   - Use clear, descriptive commit messages
   - Follow conventional commit format when possible:
     - `feat: Add new feature`
     - `fix: Fix bug in X`
     - `docs: Update documentation`
     - `test: Add tests for Y`
     - `refactor: Refactor Z`

4. **Push to your fork**
   ```bash
   git push origin feature/your-feature-name
   ```

5. **Create a Pull Request**
   - Provide a clear description of your changes
   - Reference any related issues
   - Ensure CI checks pass

## Code Review

- All pull requests require review before merging
- Address review comments promptly
- Be open to feedback and suggestions
- Keep discussions constructive and respectful

## Reporting Issues

- Use GitHub Issues to report bugs or request features
- Provide clear descriptions and steps to reproduce
- Include relevant logs and error messages
- Specify your environment (OS, .NET version, etc.)

## Security

- **Do not** commit sensitive information (passwords, API keys, etc.)
- Report security vulnerabilities privately (see [SECURITY.md](SECURITY.md))
- Use environment variables or secure configuration for sensitive data

## Documentation

- Update `README.md` for user-facing changes
- Update `docs/` for architectural or deployment changes
- Add XML documentation comments for public APIs
- Keep code comments clear and concise

## Questions?

If you have questions or need help, please:
- Open a GitHub Discussion
- Create an issue with the `question` label
- Review existing documentation in the `docs/` folder

## Additional Resources

- [Deployment Guide](docs/DEPLOYMENT.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [API Documentation](docs/API.md)

Thank you for contributing to Pulse!

