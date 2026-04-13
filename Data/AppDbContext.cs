using MediCare.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<NotaEvolucion> NotasEvolucion => Set<NotaEvolucion>();
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<Medicamento> Medicamentos => Set<Medicamento>();
    public DbSet<RecordatorioEnviado> RecordatoriosEnviados => Set<RecordatorioEnviado>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<Paciente>(entity =>
        {
            entity.HasIndex(x => x.Folio).IsUnique();
            entity.Property(x => x.Activo).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.HasIndex(x => x.Folio).IsUnique();
            entity.Property(x => x.DuracionMin).HasDefaultValue(30);
            entity.Property(x => x.Estado).HasDefaultValue("programada");
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(x => x.Paciente)
                .WithMany(x => x.Citas)
                .HasForeignKey(x => x.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Medico)
                .WithMany(x => x.Citas)
                .HasForeignKey(x => x.MedicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaEvolucion>(entity =>
        {
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(x => x.Paciente)
                .WithMany(x => x.NotasEvolucion)
                .HasForeignKey(x => x.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Cita)
                .WithMany(x => x.NotasEvolucion)
                .HasForeignKey(x => x.CitaId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Medico)
                .WithMany(x => x.NotasEvolucion)
                .HasForeignKey(x => x.MedicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Receta>(entity =>
        {
            entity.HasIndex(x => x.Folio).IsUnique();
            entity.Property(x => x.Impresa).HasDefaultValue(false);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(x => x.Paciente)
                .WithMany(x => x.Recetas)
                .HasForeignKey(x => x.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Medico)
                .WithMany(x => x.Recetas)
                .HasForeignKey(x => x.MedicoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Cita)
                .WithMany(x => x.Recetas)
                .HasForeignKey(x => x.CitaId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Nota)
                .WithMany(x => x.Recetas)
                .HasForeignKey(x => x.NotaId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Medicamento>(entity =>
        {
            entity.Property(x => x.Cantidad).HasDefaultValue(1);

            entity.HasOne(x => x.Receta)
                .WithMany(x => x.Medicamentos)
                .HasForeignKey(x => x.RecetaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RecordatorioEnviado>(entity =>
         {
             entity.Property(x => x.Canal).HasDefaultValue("sms");
             entity.Property(x => x.Estado).HasDefaultValue("enviado");
             entity.Property(x => x.EnviadoAt).HasDefaultValueSql("GETUTCDATE()");

             entity.HasOne(x => x.Cita)
                 .WithMany()
                 .HasForeignKey(x => x.CitaId)
                 .OnDelete(DeleteBehavior.Cascade);
         });
        }
}
