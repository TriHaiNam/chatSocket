namespace Patterns.State
{
    public interface IStorageState
    {
        void Handle();
        string Name { get; }
    }

    public class LoadingState : IStorageState
    {
        public string Name => "Loading";
        public void Handle() { /* log / metrics */ }
    }

    public class ReadyState : IStorageState
    {
        public string Name => "Ready";
        public void Handle() { /* log / metrics */ }
    }
}
