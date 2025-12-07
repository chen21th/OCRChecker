# OCRChecker

Screenshot capture and OCR text recognition tool for Android devices via ADB.

## Features

- **Device Selection** - Auto-detect connected Android devices via ADB
- **Screenshot Capture** - One-click screenshot from Android device
- **OCR Recognition** - Tesseract OCR engine for text extraction
- **Multi-language Support** - English and Thai language support
- **Position Tracking** - Shows text with X,Y coordinates

## Screenshots

![OCRChecker UI](screenshot.png)

## Requirements

- Windows 10/11
- .NET 9.0 Runtime
- Android device connected via ADB
- ADB (Android Debug Bridge) installed

## Installation

1. Download the latest release
2. Extract to a folder
3. Ensure `tessdata` folder contains:
   - `eng.traineddata` (English)
   - `tha.traineddata` (Thai)
4. Run `OCRChecker.exe`

## Usage

1. Connect Android device with USB debugging enabled
2. Select device from dropdown
3. Check desired languages (English/Thai)
4. Click **Capture & OCR**
5. View screenshot on left, extracted text on right

## Output Format

`
=== FULL TEXT ===
Hello World
This is sample text

Confidence: 85.50%

=== WORDS WITH POSITIONS ===
[100,200] Hello
[150,200] World
[100,250] This
...
`

## Building from Source

`ash
dotnet build
dotnet run
`

## Dependencies

- [Tesseract OCR](https://github.com/tesseract-ocr/tesseract) - OCR Engine
- [Tesseract .NET Wrapper](https://github.com/charlesw/tesseract) - .NET bindings

## License

MIT License

## Author

chen21th
