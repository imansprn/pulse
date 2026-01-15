# Build Notes for Pulse.MT4Manager.Adapter.MetaTrader4

## Current Status: DLLs Not Found

The adapter project requires DLLs from `MetaTrader4.Manager.Wrapper` which haven't been built yet. This is **expected** and **normal**.

## Why DLLs Are Missing

The `MetaTrader4.Manager.Wrapper` project includes a C++/CLI component that can only be built on **Windows with Visual Studio**. The DLLs need to be built there first.

## What This Means

### On Windows
- ✅ Build `MetaTrader4.Manager.Wrapper` first
- ✅ Copy DLLs to `libs/` folder (see `libs/README.md` for instructions)
- ✅ Then build this adapter project

## Project Configuration

The project file is configured with **three fallback options**:

1. **Local `libs` folder** (preferred) - Self-contained
2. **Environment variable** (`MT4WrapperPath`) - Flexible
3. **Relative path** - For development

All three are checked automatically. The project will use whichever one has the DLLs available.

## Next Steps

### Option 1: Build on Windows (Recommended)
1. On Windows, open `MetaTrader4.Manager.Wrapper/src/MetaTrader4.Manager.sln`
2. Build in Release/x86 configuration
3. Copy DLLs to `libs/` folder (see `libs/README.md` for instructions)
4. Build this adapter project

### Option 2: Use Pre-built DLLs
If you have pre-built DLLs from another source:
1. Copy them to `libs/` folder:
   - `MetaTrader4.Manager.Contracts.dll`
   - `MetaTrader4.Manager.ClrWrapper.dll`
   - `mtmanapi64.dll`


## Summary

**The "DLL not found" message is expected.** The project is correctly configured to find DLLs once they're built. This is a **build-time dependency**, not a design flaw.

The architecture is sound:
- ✅ `Pulse.MT4Manager.Wrapper` (contracts) - **No dependencies**
- ⏳ `Pulse.MT4Manager.Adapter.MetaTrader4` (implementation) - **Needs DLLs**, Windows-only
