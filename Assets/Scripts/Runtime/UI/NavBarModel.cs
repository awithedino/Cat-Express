namespace SandDrop.Presentation
{
    public enum NavTab { Shop = 0, Home = 1, Gallery = 2 }

    /// <summary>What a tab press changed: which tab to hide and which to show. Nothing changed when <see cref="Changed"/> is false.</summary>
    public readonly struct NavChange
    {
        public readonly bool Changed;
        public readonly NavTab Hide, Show;

        public NavChange(NavTab hide, NavTab show) { Changed = true; Hide = hide; Show = show; }
    }

    /// <summary>Which tab of the main menu is open. A locked tab never opens; pressing the open tab does nothing.</summary>
    public sealed class NavBarModel
    {
        readonly bool[] _locked = new bool[3];

        public NavBarModel(NavTab start) => Current = start;

        public NavTab Current { get; private set; }

        public bool IsLocked(NavTab tab) => _locked[(int)tab];

        public void SetLocked(NavTab tab, bool locked) => _locked[(int)tab] = locked;

        public NavChange Select(NavTab tab)
        {
            if (tab == Current || IsLocked(tab)) return default;
            var change = new NavChange(Current, tab);
            Current = tab;
            return change;
        }
    }
}
