public static class CriticalBugPipeline
{
    public static void Run()
    {
        CriticalBugRepair.Run();
        CriticalGroundSeatAudit.Run();
    }
}
