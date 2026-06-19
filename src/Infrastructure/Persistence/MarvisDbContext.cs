using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MARVIS.Domain.Entities;
using MARVIS.Application.Common.Interfaces;

namespace MARVIS.Infrastructure.Persistence;

public class MarvisDbContext : DbContext, IMarvisDbContext
{
    private readonly ICurrentUserService _currentUserService;

    public MarvisDbContext(
        DbContextOptions<MarvisDbContext> options,
        ICurrentUserService currentUserService) : base(options)
    {
        _currentUserService = currentUserService;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ToolCallRecord> ToolCallRecords => Set<ToolCallRecord>();
    public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply global query filter for Soft Delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(ConvertFilterExpression(entityType.ClrType));
            }
        }

        // Configure relationships
        modelBuilder.Entity<Conversation>()
            .HasMany(c => c.Messages)
            .WithOne(m => m.Conversation)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        SeedData(modelBuilder);
    }

    private static LambdaExpression ConvertFilterExpression(Type type)
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
        var comparison = Expression.Equal(property, Expression.Constant(false));
        return Expression.Lambda(comparison, parameter);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        var adminId = "admin-id";
        var managerId = "manager-id";
        var employeeId = "employee-id";

        modelBuilder.Entity<LeaveBalance>().HasData(
            new LeaveBalance { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), UserId = adminId, AnnualLeave = 20, MedicalLeave = 14, ReplacementLeave = 5, CreatedBy = "seed" },
            new LeaveBalance { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), UserId = managerId, AnnualLeave = 22, MedicalLeave = 15, ReplacementLeave = 6, CreatedBy = "seed" },
            new LeaveBalance { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), UserId = employeeId, AnnualLeave = 18, MedicalLeave = 12, ReplacementLeave = 4, CreatedBy = "seed" }
        );
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUserService.UserId ?? "system";

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    entry.Entity.CreatedBy = currentUserId;
                    entry.Entity.IsDeleted = false;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    entry.Entity.UpdatedBy = currentUserId;
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    entry.Entity.UpdatedBy = currentUserId;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
