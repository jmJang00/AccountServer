using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AccountServer.DB
{
	public class AppDbContext : DbContext
	{
		public DbSet<AccountDb> Accounts { get; set; }

		public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
		{

		}

		protected override void OnModelCreating(ModelBuilder builder)
		{
			builder.Entity<AccountDb>()
				.HasIndex(a => a.AccountName)
				.IsUnique();

			builder.Entity<AccountDb>()
				.HasIndex(a => a.NickName)
				.IsUnique();

            builder.Entity<AccountDb>(entity =>
            {
                entity.Property(e => e.PasswordHash)
                    .HasMaxLength(32);

                entity.Property(e => e.PasswordSalt)
                    .HasMaxLength(16);
            });
        }
    }
}
