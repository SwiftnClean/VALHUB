using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;

namespace VALHUB
{
    public class SkinImageGenerator
    {
        private static readonly Dictionary<string, string[]> WeaponSkins = new Dictionary<string, string[]>
        {
            ["classic"] = new[] { "Default", "Dot Exe", "Ego", "Hush", "Nebula", "Sakura", "Snowfall", "Wasteland", "Couture", "Infinity" },
            ["shorty"] = new[] { "Default", "Hush", "Wasteland", "Snakebite", "Wayfinder", "Catrina", "Hivemind", "Wunderkind" },
            ["frenzy"] = new[] { "Default", "Monochrome", "Nebula", "Rush", "Snowfall", "Aristocrat", "Magepunk", "Sentinels of Light", "Task Force 809", "Velocity" },
            ["ghost"] = new[] { "Default", "Ego", "Luxe", "Prism", "Serenity", "Sovereign", "Eclipse", "Magepunk", "Protocol 781-A", "Souverain" },
            ["sheriff"] = new[] { "Default", "Prism", "Death Wish", "Sakura", "Signature", "Wasteland", "Blackbeard", "ION", "Singularity", "The Depths" },
            ["stinger"] = new[] { "Default", "Aerosol", "Ego", "Hush", "Sovereign", "Hivemind", "Silvanus", "Spectrum", "Tigris" },
            ["spectre"] = new[] { "Default", "Aerosol", "Nebula", "Rush", "Silvanus", "Spitfire", "Hivemind", "Magepunk", "Protocol 781-A", "RGX 11z Pro" },
            ["bucky"] = new[] { "Default", "Aerosol", "Sakura", "Signature", "Catrina", "Neptune", "Oni", "Outpost", "Velocity" },
            ["judge"] = new[] { "Default", "Dot Exe", "Luxe", "Serenity", "Glitchpop", "Hivemind", "Imperium", "Ion", "Nitro" },
            ["bulldog"] = new[] { "Default", "Aristocrat", "Couture", "Pixel", "Spitfire", "Velocity", "Arcane", "Nitro", "VALORANT GO! Vol. 2" },
            ["guardian"] = new[] { "Default", "Aristocrat", "Infantry", "Nunca Olvidados", "Ruination", "Sovereign", "Crimsonbeast", "Ion", "RGX 11z Pro" },
            ["phantom"] = new[] { "Default", "Avalanche", "Hush", "Serenity", "Smite", "Oni", "Prime", "Singularity", "Glitchpop", "Ruination", "Protocol 781-A", "Spectrum", "Champions 2022", "Chronovoid" },
            ["vandal"] = new[] { "Default", "Avalanche", "Luxe", "Prime", "Elderflame", "Singularity", "Forsaken", "Glitchpop", "Reaver", "Sentinels of Light", "RGX 11z Pro", "Champions 2021", "Ion", "Araxys", "Prelude to Chaos", "Champions 2022", "Chronovoid", "Gaia's Vengeance", "Champions 2023", "Kuronami" },
            ["marshal"] = new[] { "Default", "Ego", "Sakura", "Smite", "Spitfire", "Wasteland", "Artisan", "Magepunk", "Singularity", "Task Force 809" },
            ["operator"] = new[] { "Default", "Luxe", "Serenity", "Spitfire", "Reaver", "Prime", "Elderflame", "Glitchpop", "Ion", "Sentinels of Light", "RGX 11z Pro", "Araxys", "Kuronami" },
            ["ares"] = new[] { "Default", "Aristocrat", "Divine Swine", "Infantry", "Nunca Olvidados", "Sakura", "Signature", "Celestial", "Doodle Buds", "Nebula", "Singularity" },
            ["odin"] = new[] { "Default", "Aerosol", "Divine Swine", "Glitchpop", "Prime", "BlastX", "Coalition Cobra", "Nitro", "Topotek" }
        };

        public static void GenerateAllSkinImages()
        {
            string baseFolder = Path.Combine(Directory.GetCurrentDirectory(), "src", "images", "weapon_icon_skins");
            
            int totalSkins = 0;
            foreach (var weapon in WeaponSkins)
            {
                totalSkins += weapon.Value.Length;
            }
            
            Console.WriteLine($"Generating {totalSkins} weapon skin images...");
            
            int currentSkin = 0;
            foreach (var weapon in WeaponSkins)
            {
                string weaponFolder = Path.Combine(baseFolder, weapon.Key);
                Directory.CreateDirectory(weaponFolder);
                
                Console.WriteLine($"Processing {weapon.Key}...");
                
                foreach (string skin in weapon.Value)
                {
                    currentSkin++;
                    string filePath = Path.Combine(weaponFolder, $"{skin}.png");
                    
                    try
                    {
                        CreateSkinImage(weapon.Key, skin, filePath);
                        Console.WriteLine($"  [{currentSkin}/{totalSkins}] Created: {skin}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  [{currentSkin}/{totalSkins}] Failed: {skin} - {ex.Message}");
                    }
                }
            }
            
            Console.WriteLine("Completed generating all weapon skin images!");
        }

        private static void CreateSkinImage(string weaponName, string skinName, string filePath)
        {
            const int width = 400;
            const int height = 200;
            
            using (var bitmap = new Bitmap(width, height))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                
                // Get skin-specific colors
                Color backgroundColor = GetSkinColor(skinName);
                Color accentColor = GetRarityColor(skinName);
                
                // Create sophisticated background
                CreateSkinBackground(graphics, backgroundColor, accentColor, width, height);
                
                // Draw realistic weapon silhouette
                DrawRealisticWeapon(graphics, weaponName, skinName, width, height);
                
                // Add premium skin effects
                if (IsPremiumSkin(skinName))
                {
                    AddPremiumEffects(graphics, skinName, width, height);
                }
                
                // Add skin name with better styling
                DrawSkinTitle(graphics, skinName, width, height);
                
                // Add weapon name
                DrawWeaponName(graphics, weaponName, width, height);
                
                // Add rarity border
                DrawRarityBorder(graphics, skinName, width, height);
                
                bitmap.Save(filePath, ImageFormat.Png);
            }
        }
        
        private static void CreateSkinBackground(Graphics graphics, Color baseColor, Color accentColor, int width, int height)
        {
            // Create multi-layer background
            using (var baseBrush = new SolidBrush(baseColor))
            {
                graphics.FillRectangle(baseBrush, 0, 0, width, height);
            }
            
            // Add diagonal gradient
            using (var gradientBrush = new LinearGradientBrush(
                new Point(0, 0), new Point(width, height),
                Color.FromArgb(80, accentColor),
                Color.FromArgb(20, accentColor)))
            {
                graphics.FillRectangle(gradientBrush, 0, 0, width, height);
            }
            
            // Add subtle pattern
            using (var patternBrush = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
            {
                for (int i = 0; i < width; i += 40)
                {
                    graphics.FillRectangle(patternBrush, i, 0, 2, height);
                }
            }
        }
        
        private static void DrawRealisticWeapon(Graphics graphics, string weaponName, string skinName, int width, int height)
        {
            Color weaponColor = GetWeaponColor(skinName);
            Color highlightColor = Color.FromArgb(100, 255, 255, 255);
            Color shadowColor = Color.FromArgb(100, 0, 0, 0);
            
            switch (weaponName.ToLower())
            {
                case "vandal":
                case "phantom":
                    DrawRifle(graphics, weaponColor, highlightColor, shadowColor, width, height);
                    break;
                case "operator":
                    DrawSniper(graphics, weaponColor, highlightColor, shadowColor, width, height);
                    break;
                case "classic":
                case "ghost":
                case "sheriff":
                    DrawPistol(graphics, weaponColor, highlightColor, shadowColor, width, height);
                    break;
                default:
                    DrawGenericWeapon(graphics, weaponColor, highlightColor, shadowColor, width, height);
                    break;
            }
        }
        
        private static void DrawRifle(Graphics graphics, Color weaponColor, Color highlight, Color shadow, int width, int height)
        {
            int centerY = height / 2;
            
            // Main body
            using (var weaponBrush = new SolidBrush(weaponColor))
            {
                graphics.FillRectangle(weaponBrush, 60, centerY - 15, 250, 30);
                graphics.FillRectangle(weaponBrush, 310, centerY - 25, 60, 50); // Stock
                graphics.FillRectangle(weaponBrush, 40, centerY - 8, 30, 16); // Barrel
            }
            
            // Highlights
            using (var highlightBrush = new SolidBrush(highlight))
            {
                graphics.FillRectangle(highlightBrush, 60, centerY - 15, 250, 8);
                graphics.FillRectangle(highlightBrush, 40, centerY - 8, 30, 4);
            }
            
            // Shadows
            using (var shadowBrush = new SolidBrush(shadow))
            {
                graphics.FillRectangle(shadowBrush, 60, centerY + 7, 250, 8);
            }
        }
        
        private static void DrawSniper(Graphics graphics, Color weaponColor, Color highlight, Color shadow, int width, int height)
        {
            int centerY = height / 2;
            
            // Main body (longer and thinner)
            using (var weaponBrush = new SolidBrush(weaponColor))
            {
                graphics.FillRectangle(weaponBrush, 50, centerY - 12, 280, 24);
                graphics.FillRectangle(weaponBrush, 330, centerY - 20, 40, 40); // Stock
                graphics.FillRectangle(weaponBrush, 30, centerY - 6, 30, 12); // Barrel
                graphics.FillRectangle(weaponBrush, 150, centerY - 25, 80, 15); // Scope
            }
            
            // Scope details
            using (var scopeBrush = new SolidBrush(Color.FromArgb(150, 50, 50, 50)))
            {
                graphics.FillEllipse(scopeBrush, 170, centerY - 22, 40, 12);
            }
        }
        
        private static void DrawPistol(Graphics graphics, Color weaponColor, Color highlight, Color shadow, int width, int height)
        {
            int centerY = height / 2;
            
            // Main body
            using (var weaponBrush = new SolidBrush(weaponColor))
            {
                graphics.FillRectangle(weaponBrush, 120, centerY - 20, 120, 40);
                graphics.FillRectangle(weaponBrush, 240, centerY - 15, 40, 30); // Grip
                graphics.FillRectangle(weaponBrush, 100, centerY - 8, 30, 16); // Barrel
            }
            
            // Trigger guard
            using (var pen = new Pen(weaponColor, 3))
            {
                graphics.DrawArc(pen, 200, centerY - 5, 30, 20, 0, 180);
            }
        }
        
        private static void DrawGenericWeapon(Graphics graphics, Color weaponColor, Color highlight, Color shadow, int width, int height)
        {
            int centerY = height / 2;
            
            using (var weaponBrush = new SolidBrush(weaponColor))
            {
                graphics.FillRectangle(weaponBrush, 80, centerY - 18, 200, 36);
                graphics.FillRectangle(weaponBrush, 280, centerY - 12, 50, 24);
            }
        }
        
        private static Color GetWeaponColor(string skinName)
        {
            return skinName.ToLower() switch
            {
                "prime" => Color.FromArgb(180, 120, 80, 150),
                "elderflame" => Color.FromArgb(180, 150, 60, 40),
                "glitchpop" => Color.FromArgb(180, 80, 200, 200),
                "reaver" => Color.FromArgb(180, 40, 40, 40),
                "ion" => Color.FromArgb(180, 100, 150, 255),
                "singularity" => Color.FromArgb(180, 150, 80, 200),
                "oni" => Color.FromArgb(180, 200, 80, 120),
                "kuronami" => Color.FromArgb(180, 20, 20, 40),
                "araxys" => Color.FromArgb(180, 80, 80, 150),
                _ => Color.FromArgb(180, 120, 130, 140)
            };
        }
        
        private static bool IsPremiumSkin(string skinName)
        {
            string lower = skinName.ToLower();
            return lower.Contains("prime") || lower.Contains("elderflame") || 
                   lower.Contains("glitchpop") || lower.Contains("reaver") ||
                   lower.Contains("singularity") || lower.Contains("ion") ||
                   lower.Contains("champions") || lower.Contains("kuronami") ||
                   lower.Contains("araxys");
        }
        
        private static void AddPremiumEffects(Graphics graphics, string skinName, int width, int height)
        {
            // Add glow effect for premium skins
            Color glowColor = GetRarityColor(skinName);
            using (var glowBrush = new SolidBrush(Color.FromArgb(30, glowColor)))
            {
                for (int i = 0; i < 5; i++)
                {
                    graphics.FillRectangle(glowBrush, i, i, width - (i * 2), height - (i * 2));
                }
            }
        }
        
        private static void DrawSkinTitle(Graphics graphics, string skinName, int width, int height)
        {
            using (var font = new Font("Segoe UI", 18, FontStyle.Bold))
            using (var textBrush = new SolidBrush(Color.White))
            using (var shadowBrush = new SolidBrush(Color.FromArgb(100, 0, 0, 0)))
            {
                var textRect = new RectangleF(0, 15, width, 35);
                var format = new StringFormat { Alignment = StringAlignment.Center };
                
                // Draw shadow
                var shadowRect = new RectangleF(2, 17, width, 35);
                graphics.DrawString(skinName.ToUpper(), font, shadowBrush, shadowRect, format);
                
                // Draw main text
                graphics.DrawString(skinName.ToUpper(), font, textBrush, textRect, format);
            }
        }
        
        private static void DrawWeaponName(Graphics graphics, string weaponName, int width, int height)
        {
            using (var font = new Font("Segoe UI", 14, FontStyle.Regular))
            using (var textBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255)))
            {
                var textRect = new RectangleF(0, height - 35, width, 25);
                var format = new StringFormat { Alignment = StringAlignment.Center };
                graphics.DrawString(weaponName.ToUpper(), font, textBrush, textRect, format);
            }
        }
        
        private static void DrawRarityBorder(Graphics graphics, string skinName, int width, int height)
        {
            Color rarityColor = GetRarityColor(skinName);
            using (var pen = new Pen(rarityColor, 4))
            {
                graphics.DrawRectangle(pen, 2, 2, width - 4, height - 4);
            }
            
            // Corner accents
            using (var accentBrush = new SolidBrush(rarityColor))
            {
                graphics.FillRectangle(accentBrush, 0, 0, 20, 4);
                graphics.FillRectangle(accentBrush, width - 20, 0, 20, 4);
                graphics.FillRectangle(accentBrush, 0, height - 4, 20, 4);
                graphics.FillRectangle(accentBrush, width - 20, height - 4, 20, 4);
            }
        }
        
        private static Color GetSkinColor(string skinName)
        {
            return skinName.ToLower() switch
            {
                "prime" => Color.FromArgb(40, 20, 60),
                "elderflame" => Color.FromArgb(60, 20, 20),
                "glitchpop" => Color.FromArgb(20, 60, 60),
                "reaver" => Color.FromArgb(30, 30, 30),
                "ion" => Color.FromArgb(20, 40, 80),
                "singularity" => Color.FromArgb(40, 20, 80),
                var name when name.Contains("champions") => Color.FromArgb(80, 60, 20),
                "oni" => Color.FromArgb(60, 20, 40),
                "sovereign" => Color.FromArgb(60, 50, 20),
                "protocol 781-a" => Color.FromArgb(20, 50, 20),
                "spectrum" => Color.FromArgb(80, 40, 80),
                "rgx 11z pro" => Color.FromArgb(40, 80, 40),
                "araxys" => Color.FromArgb(20, 20, 60),
                "kuronami" => Color.FromArgb(10, 10, 30),
                "default" => Color.FromArgb(45, 55, 65),
                _ => Color.FromArgb(35, 45, 55)
            };
        }
        
        private static void DrawWeaponDetails(Graphics graphics, string weaponName, Rectangle weaponRect)
        {
            using (var detailBrush = new SolidBrush(Color.FromArgb(120, 150, 150, 150)))
            {
                // Add weapon-specific details
                switch (weaponName.ToLower())
                {
                    case "vandal":
                    case "phantom":
                        // Rifle details
                        graphics.FillRectangle(detailBrush, weaponRect.X + 20, weaponRect.Y + 10, 200, 15);
                        graphics.FillRectangle(detailBrush, weaponRect.X + 250, weaponRect.Y + 20, 80, 40);
                        break;
                    case "operator":
                        // Sniper details
                        graphics.FillRectangle(detailBrush, weaponRect.X + 10, weaponRect.Y + 15, 250, 20);
                        graphics.FillRectangle(detailBrush, weaponRect.X + 270, weaponRect.Y + 10, 60, 30);
                        break;
                    case "classic":
                    case "ghost":
                    case "sheriff":
                        // Pistol details
                        graphics.FillRectangle(detailBrush, weaponRect.X + 50, weaponRect.Y + 20, 100, 25);
                        graphics.FillRectangle(detailBrush, weaponRect.X + 160, weaponRect.Y + 15, 40, 35);
                        break;
                    default:
                        // Generic weapon
                        graphics.FillRectangle(detailBrush, weaponRect.X + 30, weaponRect.Y + 15, 150, 20);
                        break;
                }
            }
        }
        
        private static void DrawRarityIndicator(Graphics graphics, string skinName, int width, int height)
        {
            Color rarityColor = GetRarityColor(skinName);
            using (var rarityBrush = new SolidBrush(rarityColor))
            {
                graphics.FillRectangle(rarityBrush, width - 20, 0, 20, height);
            }
        }
        
        private static Color GetRarityColor(string skinName)
        {
            return skinName.ToLower() switch
            {
                var name when name.Contains("prime") || name.Contains("elderflame") || name.Contains("glitchpop") => Color.FromArgb(255, 215, 0), // Gold
                var name when name.Contains("champions") || name.Contains("kuronami") || name.Contains("araxys") => Color.FromArgb(255, 69, 0), // Red
                var name when name.Contains("reaver") || name.Contains("singularity") || name.Contains("ion") => Color.FromArgb(138, 43, 226), // Purple
                var name when name.Contains("oni") || name.Contains("sovereign") || name.Contains("spectrum") => Color.FromArgb(30, 144, 255), // Blue
                "default" => Color.FromArgb(128, 128, 128), // Gray
                _ => Color.FromArgb(0, 255, 127) // Green
            };
        }

        // Removed Main method to avoid conflict with existing Program.cs
    }
}
