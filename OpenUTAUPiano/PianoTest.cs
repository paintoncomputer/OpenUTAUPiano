using Avalonia.Threading;
using OpenUtau.Core;
using OpenUtau.Core.Editing;
using OpenUtau.Core.Ustx;

namespace OpenUTAUPiano
{
    public class PianoTest : BatchEdit
    {
        public string Name => "TestRename";
        private static string CurrentLyric = "";
        private readonly string watchPath = @PathManager.Inst.PluginsPath + "/Lyrics.txt";
        private readonly FileSystemWatcher watcher;
        public PianoTest() {
            var dir = Path.GetDirectoryName(watchPath)!;
            var file = Path.GetFileName(watchPath);
            watcher = new FileSystemWatcher(dir,file)
            {
                NotifyFilter = NotifyFilters.LastWrite
            };

            watcher.Changed += ListenForText;

            watcher.EnableRaisingEvents = true;
        }
        private void ListenForText(object sender, FileSystemEventArgs e)
        {
                Thread.Sleep(50);
                Dispatcher.UIThread.Post(() =>
                {
                    var doc = DocManager.Inst;
                    var project = doc.Project;
                    if (project == null || project.parts.Count == 0) return;

                    if (project.parts[0] is UVoicePart voicePart)
                    {
                        CurrentLyric = File.ReadAllText(watchPath);
                        Run(doc.Project, voicePart, new List<UNote>(voicePart.notes), doc);
                    }
                });
        }
        public void Run(UProject project, UVoicePart part, List<UNote> selectedNotes, DocManager docManager)
        {
            var targetNotes = part.notes.ToList();
            DocManager doc = DocManager.Inst;
            doc.StartUndoGroup();
            foreach (var notes in targetNotes)
            {
                doc.ExecuteCmd(new RemoveNoteCommand(part, notes));
            }
            int Delta1 = (180 + (100 * CurrentLyric.Length) + (10 * CurrentLyric.Split(" ").Length) + (30 * CurrentLyric.Split(",").Length) + (60 * CurrentLyric.Split(".").Length) + (60 * CurrentLyric.Split("!").Length) + (60 * CurrentLyric.Split("?").Length)) - part.duration;
            doc.ExecuteCmd(new ResizeVoicePartCommand(project, part, Delta1, true));
            int LastPos = 180;
            string[] Split = CurrentLyric.Split(" ");
            for (int i = 0; i < Split.ToList().Count; i++)
            {
                int Delta3 = (30 * Split[i].Split(",").Length) + (60 * Split[i].Split(".").Length) + (60 * Split[i].Split("!").Length) + (60 * Split[i].Split("?").Length) - 210;
                UNote note = project.CreateNote(60,LastPos, (100 * Split[i].Length) + (Delta3/2));
                note.lyric = Split[i];
                LastPos = LastPos + 10 + (100 * Split[i].Length) + Delta3;
                doc.ExecuteCmd(new AddNoteCommand(part, note));
            }
            doc.ExecuteCmd(new MovePartCommand(project, part, 0,part.trackNo));
            doc.EndUndoGroup();
        }
    }
}