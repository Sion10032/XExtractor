# XExtractor

English | [简体中文](README.zh-CN.md)

A .NET tool for detecting and extracting embedded archives from concatenated binary files. XExtractor can handle media files (images, videos) with appended archive files (ZIP, RAR, 7Z, etc.).

## Features

- **Smart Detection**: Automatically detects concatenated files by finding archive signatures after media data
- **Format Support**: Supports ZIP, RAR, 7Z, ISO, XZ, TAR, GZ, and more archive formats
- **Media Parsing**: Accurately parses MKV, MP4, and common image formats to find file boundaries
- **CLI Mode**: Full-featured command-line interface for batch processing
- **TUI Mode**: *(TODO)* Interactive terminal user interface for visual file browsing and extraction
- **Smart Extraction**: Optional smart mode creates directories when archive contents are ambiguous
- **Password Protection**: Supports password-protected archives with interactive password input
- **Progress Tracking**: Real-time progress display for extraction operations

## Requirements

- .NET 10.0 SDK

## Installation

### Building from Source

```bash
git clone <repository-url>
cd XExtractor
dotnet build
```

## Usage

### CLI Mode

```bash
# Process a single file
dotnet run -- <file-path>

# Process with options
dotnet run -- <file-path> --depth 2 --password mypass --smart --yes

# Process a directory recursively
dotnet run -- <directory-path>

# Show help
dotnet run -- --help
```

#### Options

- `<path>` - File or directory path (if not specified, TUI mode will launch)
- `--depth, -d <level>` - Subdirectory processing depth (0 for unlimited, default: 0)
- `--password, -p <password>` - Archive password
- `--smart, -s` - Smart mode: create directory if archive top-level is not single file/folder
- `--yes, -y` - Skip confirmation prompts

#### Examples

```bash
# Extract archive from video file
dotnet run -- video.mp4

# Process all files in downloads folder
dotnet run -- ~/Downloads

# Extract with password and auto-confirm
dotnet run -- archive.zip -p mypassword -y
```

### TUI Mode

*(TODO - Work in Progress)*

Launch TUI mode by running without arguments:
```bash
dotnet run
```

#### Planned TUI Features

- [ ] Interactive file browser with directory navigation
- [ ] Visual archive content tree view
- [ ] Interactive file selection for extraction
- [ ] Password input dialog
- [ ] Real-time extraction progress display
- [ ] Keyboard shortcuts (Q to quit, Enter to select, etc.)

**Note**: TUI mode currently uses Terminal.Gui v2.0.0-develop (pre-release). Implementation is in progress.

## Architecture

### Core Components

#### BinaryFileDetector
Main detection engine that identifies concatenated files by:
1. Scanning file header with `MediaInspector` to identify media type
2. Using appropriate parser to determine media file length
3. Scanning byte-by-byte from media end position using `ArchiveInspector`
4. Returning split position when archive signature is found (confidence >= 4000 points)

#### File Parsers
- **MkvParser** - Parses Matroska/EBML structure with variable-length integer decoding per RFC 8794
- **Mp4Parser** - Parses MP4 box structure (ISO BMFF format) with known box type whitelist
- **ImageParser** - Parses JPEG, PNG, GIF, BMP, TIFF formats with format-specific end detection

#### Processing Pipeline
- **FileProcessor** - Orchestrates detection, extraction, and tree building
- **ArchiveExtractor** - Handles archive extraction using SharpCompress
- **NodeTreeBuilder** - Builds file tree representation for display

#### User Interface
- **CliModeHandler** - CLI mode with progress tracking and batch processing
- **TuiModeHandler** *(TODO)* - TUI mode using Terminal.Gui v2
- **FileBrowserView** *(TODO)* - File browser component
- **ExtractorView** *(TODO)* - Extraction interface component

### Detection Flow

1. Scan file header for media type signatures
2. Parse media file structure to find exact media data end position
3. Starting from media end, scan byte-by-byte for archive signatures
4. When archive header found, extract and display contents
5. Offer to extract to appropriate location

## Dependencies

- **Mime-Detective** + **Mime-Detective.Definitions.Condensed** - File type detection from magic bytes
- **SharpCompress** - Archive extraction library
- **Terminal.Gui** (v2.0.0-develop) - TUI framework *(pre-release)*
- **System.CommandLine** - CLI argument parsing

## Development

### Project Structure

```
XExtractor/
├── Parser/
│   ├── IFileParser.cs      # Parser interface
│   ├── MkvParser.cs        # Matroska/EBML parser
│   ├── Mp4Parser.cs        # MP4 box parser
│   └── ImageParser.cs      # Image format parser
├── Tui/
│   ├── TuiModeHandler.cs   # TUI mode handler
│   ├── FileBrowserView.cs  # File browser component
│   └── ExtractorView.cs    # Extraction interface
├── BinaryFileDetector.cs   # Detection engine
├── FileProcessor.cs        # Processing pipeline
├── ArchiveExtractor.cs     # Archive extraction
├── CliModeHandler.cs       # CLI mode handler
└── Program.cs              # Entry point
```

### Build and Run

```bash
# Build
dotnet build

# Run
dotnet run

# Build and run in one command
dotnet run --project XExtractor.csproj
```

## Status

- [x] Core detection engine
- [x] MKV parser
- [x] MP4 parser
- [x] Image parser
- [x] Archive extraction
- [x] CLI mode
- [ ] TUI mode *(in development)*
- [ ] Configuration file support
- [ ] Multi-threaded batch processing

## Roadmap

### v0.2
- [ ] Complete TUI mode implementation
- [ ] Add configuration file support
- [ ] Improve error handling

### v0.3
- [ ] Multi-threaded batch processing
- [ ] Custom extraction path option
- [ ] File type filters

### v1.0
- [ ] Full test coverage
- [ ] Performance optimizations
- [ ] Documentation completion
