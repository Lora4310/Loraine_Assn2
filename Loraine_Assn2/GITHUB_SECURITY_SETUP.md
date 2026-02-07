# GitHub Security Scanning Configuration

## 1. Enable Dependabot (Automatic Dependency Updates)

Create `.github/dependabot.yml`:

```yaml
version: 2
updates:
  # Enable version updates for NuGet packages
  - package-ecosystem: "nuget"
    directory: "/"
    schedule:
      interval: "weekly"
    open-pull-requests-limit: 10
    labels:
      - "dependencies"
      - "security"
    reviewers:
      - "your-username"
    
  # Enable version updates for npm packages (if you have any)
  - package-ecosystem: "npm"
    directory: "/"
    schedule:
      interval: "weekly"
    open-pull-requests-limit: 5
```

---

## 2. Enable CodeQL Analysis (Advanced Security)

Create `.github/workflows/codeql-analysis.yml`:

```yaml
name: "CodeQL Security Scan"

on:
  push:
    branches: [ "main", "master" ]
  pull_request:
    branches: [ "main", "master" ]
  schedule:
    - cron: '0 0 * * 1'  # Run every Monday at midnight

jobs:
  analyze:
    name: Analyze
    runs-on: ubuntu-latest
    permissions:
      actions: read
      contents: read
      security-events: write

    strategy:
      fail-fast: false
      matrix:
        language: [ 'csharp', 'javascript' ]

    steps:
    - name: Checkout repository
      uses: actions/checkout@v3

    - name: Initialize CodeQL
      uses: github/codeql-action/init@v2
      with:
        languages: ${{ matrix.language }}

    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '8.0.x'

    - name: Restore dependencies
      run: dotnet restore

    - name: Build
      run: dotnet build --no-restore

    - name: Perform CodeQL Analysis
      uses: github/codeql-action/analyze@v2
```

---

## 3. OWASP Dependency Check

Create `.github/workflows/dependency-check.yml`:

```yaml
name: "OWASP Dependency Check"

on:
  push:
    branches: [ "main", "master" ]
  pull_request:
    branches: [ "main", "master" ]
  schedule:
    - cron: '0 2 * * 0'  # Run every Sunday at 2 AM

jobs:
  dependency-check:
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout code
      uses: actions/checkout@v3
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '8.0.x'
        
    - name: Run OWASP Dependency Check
      uses: dependency-check/Dependency-Check_Action@main
      with:
        project: 'Ace-Job-Agency'
        path: '.'
        format: 'HTML'
        
    - name: Upload Dependency Check Report
      uses: actions/upload-artifact@v3
      with:
        name: dependency-check-report
        path: reports/
```

---

## 4. Security Scanning Workflow

Create `.github/workflows/security-scan.yml`:

```yaml
name: "Security Scan"

on:
  push:
    branches: [ "main", "master" ]
  pull_request:
    branches: [ "main", "master" ]
  workflow_dispatch:

jobs:
  security-scan:
    name: Security Analysis
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout repository
      uses: actions/checkout@v3
      
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '8.0.x'
        
    - name: Restore dependencies
      run: dotnet restore
      
    - name: Build
      run: dotnet build --no-restore --configuration Release
      
    - name: Run Security DevSkim
      uses: microsoft/DevSkim-Action@v1
      
    - name: Upload DevSkim Results to GitHub
      uses: github/codeql-action/upload-sarif@v2
      with:
        sarif_file: devskim-results.sarif
```

---

## 5. Enable GitHub Security Features

### Via GitHub Web Interface:

1. **Go to Repository Settings ? Security**
   
2. **Enable Dependabot:**
   - Click "Enable Dependabot alerts"
   - Click "Enable Dependabot security updates"
   - Click "Enable Dependabot version updates"

3. **Enable Code Scanning:**
   - Go to "Code security and analysis"
   - Click "Set up" for "Code scanning"
   - Choose "CodeQL Analysis"
   - Commit the workflow file

4. **Enable Secret Scanning:**
   - Enable "Secret scanning"
   - Enable "Push protection"

5. **Security Advisories:**
   - Enable "Private vulnerability reporting"

---

## 6. Local Security Scanning Tools

### Install Security DevSkim (VS Code Extension):
```bash
code --install-extension ms-cst-e.devskim
```

### Install .NET Security Analyzer:
```bash
dotnet tool install --global security-scan
dotnet security-scan analyze Loraine_Assn2.sln
```

### Run Roslyn Security Analyzers:

Add to `.csproj`:
```xml
<ItemGroup>
  <PackageReference Include="Microsoft.CodeAnalysis.NetAnalyzers" Version="8.0.0">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
  </PackageReference>
  <PackageReference Include="SonarAnalyzer.CSharp" Version="9.16.0.82469">
    <PrivateAssets>all</PrivateAssets>
    <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
  </PackageReference>
</ItemGroup>
```

---

## 7. SonarQube/SonarCloud Integration

### For SonarCloud (Free for public repos):

Create `.github/workflows/sonarcloud.yml`:

```yaml
name: SonarCloud Security Analysis

on:
  push:
    branches: [ "main", "master" ]
  pull_request:
    branches: [ "main", "master" ]

jobs:
  sonarcloud:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v3
      with:
        fetch-depth: 0
        
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '8.0.x'
        
    - name: Cache SonarCloud packages
      uses: actions/cache@v3
      with:
        path: ~/.sonar/cache
        key: ${{ runner.os }}-sonar
        
    - name: Install SonarCloud scanner
      run: dotnet tool install --global dotnet-sonarscanner
      
    - name: Build and analyze
      env:
        GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
        SONAR_TOKEN: ${{ secrets.SONAR_TOKEN }}
      run: |
        dotnet-sonarscanner begin /k:"your-project-key" /o:"your-org" /d:sonar.token="${{ secrets.SONAR_TOKEN }}" /d:sonar.host.url="https://sonarcloud.io"
        dotnet build
        dotnet-sonarscanner end /d:sonar.token="${{ secrets.SONAR_TOKEN }}"
```

---

## 8. Recommended GitHub Repository Settings

### Branch Protection Rules:
- Require pull request reviews
- Require status checks to pass (CodeQL, Dependency Check)
- Require signed commits
- Include administrators

### Security Policy:
Create `SECURITY.md`:

```markdown
# Security Policy

## Reporting a Vulnerability

If you discover a security vulnerability, please send an email to security@acejobagency.com

Please include:
- Description of the vulnerability
- Steps to reproduce
- Potential impact
- Suggested fix (if available)

We will respond within 48 hours.

## Supported Versions

| Version | Supported          |
| ------- | ------------------ |
| 1.0.x   | :white_check_mark: |

## Security Measures

- Email-based Two-Factor Authentication
- Password complexity requirements
- Account lockout after failed attempts
- Session management and timeout
- Input validation and sanitization
- HTTPS enforcement
- Regular security updates
```

---

## 9. Scheduled Security Scans

### Weekly Security Report:

Create `.github/workflows/weekly-security-report.yml`:

```yaml
name: "Weekly Security Report"

on:
  schedule:
    - cron: '0 8 * * 1'  # Every Monday at 8 AM
  workflow_dispatch:

jobs:
  security-report:
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout code
      uses: actions/checkout@v3
      
    - name: Run Security Audit
      run: |
        echo "## Security Scan Summary" > security-report.md
        echo "Date: $(date)" >> security-report.md
        echo "" >> security-report.md
        
    - name: Check for vulnerable dependencies
      run: dotnet list package --vulnerable --include-transitive
      
    - name: Check for outdated packages
      run: dotnet list package --outdated
```

---

## 10. Setup Instructions

### Step 1: Create Directory Structure
```bash
mkdir -p .github/workflows
```

### Step 2: Create Configuration Files
Copy the YAML files above into `.github/workflows/` directory

### Step 3: Set Up Secrets (if using SonarCloud)
Go to Repository Settings ? Secrets ? Actions:
- Add `SONAR_TOKEN`

### Step 4: Enable GitHub Features
- Go to Settings ? Code security and analysis
- Enable all security features

### Step 5: Commit and Push
```bash
git add .github/
git commit -m "Add security scanning workflows"
git push origin main
```

---

## 11. Monitoring and Alerts

### Email Notifications:
- Go to GitHub Settings (Personal) ? Notifications
- Enable "Email" for security alerts
- Check "Dependabot alerts"
- Check "Code scanning alerts"

### Slack Integration (Optional):
Install GitHub app in Slack and subscribe to:
```
/github subscribe owner/repo security-alerts
```

---

## Summary

**Automated Security Scanning Includes:**

? Dependabot (Dependency Updates)
? CodeQL (Code Analysis)
? OWASP Dependency Check
? DevSkim (Security Linting)
? SonarCloud (Code Quality & Security)
? Secret Scanning
? Weekly Security Reports

**All scans run automatically on:**
- Every push to main branch
- Every pull request
- Weekly schedule
- On-demand (workflow_dispatch)

**Results are:**
- Displayed in GitHub Security tab
- Sent via email notifications
- Available as downloadable reports
- Integrated with pull request checks

---

**Next Steps:**

1. Create `.github/workflows` directory
2. Add the workflow files
3. Enable GitHub security features
4. Configure email notifications
5. Monitor security alerts regularly

**Security scanning is now automated!** ???
