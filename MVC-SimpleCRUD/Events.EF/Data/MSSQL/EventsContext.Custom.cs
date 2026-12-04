using Microsoft.EntityFrameworkCore;

namespace Events.EF.Data.MSSQL;

public partial class EventsContext
{
  partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
  {
    modelBuilder
      .HasDbFunction(typeof(DbJson).GetMethod(nameof(DbJson.JsonValue))!)
      .HasName("JSON_VALUE")
      .IsBuiltIn();
  }
}
