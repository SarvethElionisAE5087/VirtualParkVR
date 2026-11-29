using SerenityPeaks.EditorTools;
public static class Phase6Steps {
 public static string Prepare(){SerenityPhase6Plants.Prepare();return "Plant prefabs prepared";}
 public static string Plant(){SerenityPhase6Plants.Plant();return "Planting saved";}
 public static string Fountain(){SerenityPhase6Fountain.Run();return "Fountain and journal saved";}
 public static string Conifers(){SerenityPhase6Conifers.Run();return "Conifers saved";}
 public static string Routes(){SerenityPhase6Landscape.Routes();return "Routes saved";}
}
