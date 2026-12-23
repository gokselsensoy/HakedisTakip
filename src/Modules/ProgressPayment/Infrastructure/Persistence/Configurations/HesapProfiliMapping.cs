using Modules.ProgressPayment.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.ProgressPayment.Infrastructure.Persistence.Configurations
{
    internal static class HesapProfiliMapping
    {
        /// <summary>
        /// HesapProfili value object'ini sahibinin tablosuna kolon olarak gömer. TeminatOrani, KdvOrani ve
        /// KdvTevkifatOrani kolon adları Faz 1 öncesi şemayla aynıdır; mevcut veriler korunur.
        /// </summary>
        public static void Map<TOwner>(OwnedNavigationBuilder<TOwner, HesapProfili> o) where TOwner : class
        {
            o.Property(x => x.Mod).HasColumnName("HesapModu").HasConversion<string>().HasMaxLength(10).IsRequired();
            o.Property(x => x.KdvOrani).HasColumnName("KdvOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.AliciTuru).HasColumnName("AliciTuru").HasConversion<string>().HasMaxLength(20).IsRequired();
            o.Property(x => x.KdvTevkifatOrani).HasColumnName("KdvTevkifatOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.TevkifatKodu).HasColumnName("TevkifatKodu").HasMaxLength(10).IsRequired();
            o.Property(x => x.TevkifatEsigiKdvDahil).HasColumnName("TevkifatEsigiKdvDahil").HasPrecision(18, 2).IsRequired();
            o.Property(x => x.StopajOrani).HasColumnName("StopajOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.DamgaVergisiOrani).HasColumnName("DamgaVergisiOrani").HasPrecision(7, 6).IsRequired();
            o.Property(x => x.TeminatOrani).HasColumnName("TeminatOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.AvansTutari).HasColumnName("AvansTutari").HasPrecision(18, 2).IsRequired();
            o.Property(x => x.AvansMahsupKatsayisi).HasColumnName("AvansMahsupKatsayisi").HasPrecision(4, 2).IsRequired();
            o.Property(x => x.GunlukGecikmeCezasiOrani).HasColumnName("GunlukGecikmeCezasiOrani").HasPrecision(7, 6).IsRequired();
            o.Property(x => x.GecikmeCezasiTavanOrani).HasColumnName("GecikmeCezasiTavanOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.FiyatFarkiTeminatOrani).HasColumnName("FiyatFarkiTeminatOrani").HasPrecision(5, 4).IsRequired();
            o.Property(x => x.IsArtisiLimitOrani).HasColumnName("IsArtisiLimitOrani").HasPrecision(5, 4).IsRequired();
        }
    }
}
