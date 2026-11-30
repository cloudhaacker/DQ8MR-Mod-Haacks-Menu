// Stands in for another mod's page (like the Save Manager's screen): implements the toolkit's ISubScreen.
public class FakePage : DQ8MR.Mods.Toolkit.ISubScreen {
  public int Entered, Ticks;
  public void Enter() { Entered++; }
  public bool Tick() { Ticks++; return Ticks < 3; }
  public void Draw(DQ8MR.Mods.Toolkit.OverlaySkin k) { }
}
public class NotAPage { }
