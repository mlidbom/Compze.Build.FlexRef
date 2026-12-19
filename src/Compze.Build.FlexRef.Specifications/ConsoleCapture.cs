using Xunit;

// The sync reports what it does on the console. Captured, what a test's sync prints is its own test's output, which its
// specifications read through TestContext, while tests run in parallel.
[assembly: CaptureConsole]
