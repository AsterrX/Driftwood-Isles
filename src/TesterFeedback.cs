using Raylib_cs;

namespace Driftwood;

/// <summary>Feedback from the pause menu to the admin's inbox, against a local relay: cd relay, npm run dev.</summary>
public static partial class Tester
{
    static void Feedbacks()
    {
        Session.ShowReveals = false;
        Check(Feedback.Sort("the game crashed when I sold my fish") == "bug", "a crash sorts as a bug");
        Check(Feedback.Sort("I got the stormbringer rod too quickly, the chance is too high") == "balance", "chances sort as balance");
        Check(Feedback.Sort("you should add pets, it would be cool") == "idea", "an idea");
        Check(Feedback.Sort("the rod animation looks weird") == "looks", "looks");
        Check(Feedback.Sort("hello") == "other", "anything else");

        Game.StartSession(new Profile { Name = "Robin", Level = 12, LastIsland = "Frostpine" }, 2); var s = ((PlayScreen)Game.Screen).S; Frames(5);
        s.Menu = new PauseMenu(s); Frames(3); Shot("fb_pause");
        var m = new FeedbackMenu(s); s.Menu = m; Frames(3);
        string stamp = "test " + Guid.NewGuid().ToString("N")[..6];
        Input.SimTyped = stamp + " when I walk on the side of the mountain I get stuck and can't walk down"; Frames(3);
        Check(m.Kind == "bug", "it sorts itself while I type: " + m.Kind);
        Shot("fb_typing");
        Input.SimPressed.Add(KeyboardKey.Enter); Frames(1);
        Check(Until(10, () => m.Sent != null), "it sends"); Frames(3);
        Check(m.Sent == "Sent!" && Feedback.Waiting == 0, "and the relay has it: " + m.Sent);
        Shot("fb_sent");

        // the admin reads it in the harbour master's desk
        Account.SignIn("Mr.Pickle", "test-admin-pw", false, e => Check(e == null, "the admin signs in: " + e));
        Check(Until(20, () => Account.Admin && !Account.Busy), "signed in as the admin");
        var a = new AdminMenu(s); s.Menu = a; a.SetTab(6); Frames(2);
        Inbox.Refresh();
        Check(Until(10, () => Inbox.Count > 0), "the inbox has notes: " + Inbox.Status); Frames(3);
        Shot("fb_inbox");
        Account.SignOut(); Account.Finish(3000);
        Console.WriteLine(fails == 0 ? "FEEDBACK OK" : $"FEEDBACK: {fails} FAILED");
    }
}
