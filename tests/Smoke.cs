using System;
using System.IO;

partial class Sky
{
    static void Require(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        Console.WriteLine("PASS  " + label);
    }

    // Standalone CI entry point. No window, microphone, Ollama or desktop actions.
    public static int SmokeTest()
    {
        Require(CleanSpeech("Hey, Sky! Open Calculator.") == "hey sky open calculator", "wake punctuation");
        Require(Wake("hey guys open calculator") == "", "ignore similar phrases");
        Require(Wake("hey sky open files") == "open files", "preserve inline command");
        Require(Quick("open calculator").target == "calculator", "app routing");
        Require(Quick("open chrome and run something") == null, "no partial match");
        var search = Quick("open edge and search youtube for gyan therapy");
        Require(search != null && search.target == "youtube@edge" && search.value == "gyan therapy", "browser search");
        Require(!Valid(new Step("draft", "../demo.py", "test")), "reject draft traversal");
        Require(!Valid(new Step("run", "cmd")), "reject arbitrary actions");
        Require(!Valid(new Step("click", "edge:Delete")), "reject destructive controls");
        Require(Incomplete("search youtube for") && !Incomplete("open music"), "pause handling");
        using (var detector = new SpeechDecoder())
        {
            Require(CaptureTest(detector, new byte[64000]).Count == 0, "native detector and silence gate");
        }
        Require(File.Exists(Path.Combine(root, "transcribe", "small.en.bin")), "local model installed");
        return 0;
    }
}

class SmokeRunner
{
    [STAThread]
    public static int Main()
    {
        return Sky.SmokeTest();
    }
}
