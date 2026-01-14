# Security Policy

## Supported Versions

We provide security updates for the following versions:

| Version | Supported          |
| ------- | ------------------ |
| Latest  | :white_check_mark: |
| < Latest| :x:                |

## Reporting a Vulnerability

We take security vulnerabilities seriously. If you discover a security vulnerability, please follow these steps:

### 1. **Do NOT** create a public GitHub issue

Security vulnerabilities should be reported privately to prevent exploitation.

### 2. Contact Information

Please report security vulnerabilities by emailing: **[your-email@example.com]**

Include the following information:
- Description of the vulnerability
- Steps to reproduce
- Potential impact
- Suggested fix (if available)

### 3. Response Timeline

- **Initial Response**: Within 48 hours
- **Status Update**: Within 7 days
- **Resolution**: Depends on severity and complexity

### 4. Disclosure Policy

- We will acknowledge receipt of your report
- We will keep you informed of the progress
- We will credit you in the security advisory (if desired)
- We will coordinate public disclosure after a fix is available

## Security Best Practices

### For Users

- Keep your .NET runtime and dependencies up to date
- Use secure configuration management (environment variables, Azure Key Vault, etc.)
- Never commit sensitive data (passwords, API keys) to version control
- Use HTTPS for all API communications
- Regularly review and rotate credentials
- Monitor application logs for suspicious activity

### For Developers

- Follow secure coding practices
- Validate and sanitize all inputs
- Use parameterized queries (if applicable)
- Implement proper authentication and authorization
- Keep dependencies updated
- Review security advisories for dependencies
- Use secure defaults in configuration

## Known Security Considerations

### MT4 Connection Security

- MT4 Manager API connections use unencrypted protocols by default
- Consider using VPN or secure network tunnels for production deployments
- Store MT4 credentials securely (environment variables, secure vaults)

### P/Invoke Safety

- The system uses P/Invoke to interact with native MT4 DLLs
- Ensure `mtmanapi64.dll` is from a trusted source
- Validate DLL integrity before loading

### Configuration Security

- Never commit `appsettings.Production.json` with real credentials
- Use environment variables or secure configuration providers
- Rotate credentials regularly

## Security Updates

Security updates will be:
- Released as patch versions
- Documented in release notes
- Tagged with security labels in GitHub

## Additional Resources

- [.NET Security Documentation](https://docs.microsoft.com/en-us/dotnet/standard/security/)
- [OWASP Top 10](https://owasp.org/www-project-top-ten/)
- [CWE Top 25](https://cwe.mitre.org/top25/)

Thank you for helping keep Pulse secure!

