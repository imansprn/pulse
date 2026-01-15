# MetaTrader4.Manager.Wrapper DLLs

This folder contains the compiled DLLs from `MetaTrader4.Manager.Wrapper` that are required by this adapter.

## ⚠️ Current Status: DLLs Not Found (Expected)

**This is normal!** The DLLs haven't been built yet because:
- The wrapper requires Windows + Visual Studio to build (C++/CLI project)
- You're currently on macOS/Linux where it cannot be built
- The DLLs will be available after building on Windows

**The project is correctly configured** - it will automatically find the DLLs once they're built and copied here.

## Required Files

1. **MetaTrader4.Manager.Contracts.dll** - Contracts/definitions
2. **MetaTrader4.Manager.ClrWrapper.dll** - C++/CLI wrapper implementation
3. **mtmanapi64.dll** - Native MT4 Manager API (64-bit)

## How to Populate This Folder

### Step 1: Build MetaTrader4.Manager.Wrapper

First, you need to build the `MetaTrader4.Manager.Wrapper` solution to generate the DLLs:

**Using Visual Studio:**
1. Open `MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.sln`
2. Set configuration to `Release` and platform to `x86` (or `AnyCPU`)
3. Build the solution (Build → Build Solution)

**Using MSBuild/Command Line:**
```bash
# From the Pulse project root
cd MetaTrader4.Manager.Wrapper/src
msbuild MetaTrader4.Manager.sln /p:Configuration=Release /p:Platform=x86
```

**Using dotnet CLI (if the projects support it):**
```bash
cd MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.Contracts
dotnet build -c Release

cd ../MetaTrader4.Manager.ClrWrapper
dotnet build -c Release
```

### Step 2: Copy DLLs to libs Folder

Copy DLLs manually:
```bash
# From the Pulse project root
# Create libs directory if it doesn't exist
mkdir -p src/Pulse.MT4Manager.Adapter.MetaTrader4/libs

# Copy Contracts DLL (adjust path based on actual build output)
cp MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.Contracts/bin/x86/Release/MetaTrader4.Manager.Contracts.dll \
   src/Pulse.MT4Manager.Adapter.MetaTrader4/libs/ 2>/dev/null || \
cp MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.Contracts/bin/Release/MetaTrader4.Manager.Contracts.dll \
   src/Pulse.MT4Manager.Adapter.MetaTrader4/libs/

# Copy ClrWrapper DLL (adjust path based on actual build output)
cp MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.ClrWrapper/bin/x86/Release/MetaTrader4.Manager.ClrWrapper.dll \
   src/Pulse.MT4Manager.Adapter.MetaTrader4/libs/ 2>/dev/null || \
cp MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.ClrWrapper/bin/Release/MetaTrader4.Manager.ClrWrapper.dll \
   src/Pulse.MT4Manager.Adapter.MetaTrader4/libs/

# Copy native MT4 DLL
cp MetaTrader4.Manager.Wrapper/Libraries/mtmanapi/mtmanapi64.dll \
   src/Pulse.MT4Manager.Adapter.MetaTrader4/libs/
```

**Note:** The build output path may vary. Adjust the paths above based on your actual build output location.

### Option 2: Use NuGet Package
If `MetaTrader4.Manager.Wrapper` is published as a NuGet package, reference it instead:

```xml
<PackageReference Include="MetaTrader4.Manager.Wrapper" Version="x.x.x" />
```

### Option 3: Use Environment Variable
Set `MT4WrapperPath` environment variable to point to the wrapper location:

```bash
export MT4WrapperPath=/path/to/MetaTrader4.Manager.Wrapper
```

## Benefits

- **Self-contained**: The adapter project doesn't depend on the wrapper source location
- **Removable**: You can delete this adapter and create a new one without affecting the wrapper
- **Portable**: The DLLs travel with the project, making it easier to build on different machines

## Note

The `Pulse.MT4Manager.Wrapper` project (the contracts/interfaces) has **NO dependency** on `MetaTrader4.Manager.Wrapper`. Only this adapter project depends on it.
