namespace SpiceSharpGUI.Windows.ViewModels
{
    public class SummarySimulationStatistics
    {
        public int SimulationCount { get; internal set; }
        public double BehaviorCreationTime { get; set; }
        public long SetupTime { get; internal set; }
        public long ValidationTime { get; internal set; }
        public long ExecutionTime { get; internal set; }
        public long FinishTime { get; internal set; }
        public long TotalSimulationsTime { get; internal set; }
    }
}
