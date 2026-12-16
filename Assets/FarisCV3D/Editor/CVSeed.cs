using System.Collections.Generic;
using UnityEngine;

namespace FarisCV3D.Editor
{
    /// <summary>
    /// Starting content for the CV asset, taken from fariszaidan.site.
    /// It is only used when the asset is first created; after that, edit the asset itself.
    /// </summary>
    public static class CVSeed
    {
        static List<string> L(params string[] s) => new List<string>(s);
        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.white;

        public static void Fill(CVData d)
        {
            d.fullName = "Faris Zaidan";
            d.headline = "Junior AI/ML Engineer";
            d.location = "Bursa, Turkey";
            d.tagline = "Junior AI/ML Engineer pivoting from a network engineering background. Looking for job opportunities and new technologies to learn.";
            d.sections = new List<CVSection> { About(), Work(), Projects(), Education(), Certifications(), Skills(), Contact() };
        }

        static CVSection About() => new CVSection
        {
            title = "Hi, Faris here.",
            pixelLabel = "ABOUT ME",
            station = StationKind.Tree,
            accent = Hex("#F2B233"),
            intro = "Junior AI/ML Engineer pivoting from a network engineering background.",
            entries = new List<CVEntry>
            {
                new CVEntry
                {
                    heading = "Faris Zaidan",
                    organisation = "Junior AI/ML Engineer",
                    location = "Nilüfer, Bursa, Turkey",
                    bullets = L(
                        "Computer Teaching & Education student at Bursa Uludağ University, focusing on AI, data engineering and EdTech.",
                        "Hands-on experience with data pipelines, networking and data optimisation, plus active leadership in student organisations.",
                        "Seeking junior AI/ML and data roles, and always learning new technologies."),
                },
                new CVEntry
                {
                    heading = "Languages",
                    tags = L("English · C2", "Turkish · C1", "Indonesian · native"),
                },
            }
        };

        static CVSection Work() => new CVSection
        {
            title = "Work Experience",
            pixelLabel = "WORK",
            station = StationKind.Tree,
            accent = Hex("#FF7A45"),
            intro = "From a nationwide Cisco refresh across 40+ branches to computer vision at Bluesense AI.",
            entries = new List<CVEntry>
            {
                new CVEntry
                {
                    heading = "AI Engineer Intern", organisation = "Bluesense AI",
                    location = "Istanbul, Turkey", dates = "Jun 2026 – Aug 2026",
                    bullets = L(
                        "Annotated and curated 1,600+ dermatology images (1,000+ blackheads, 500+ hyperpigmentation, 100+ rosacea) to train computer vision models for an automated skin detection app.",
                        "Managed annotation workflows in Roboflow, producing structured JSON and COCO-formatted labels for object detection.",
                        "Fine-tuned a pre-trained computer vision model with Keras, reaching 90% classification accuracy across skin cancer subtypes."),
                    tags = L("Computer Vision", "Keras", "Roboflow", "COCO"),
                },
                new CVEntry
                {
                    heading = "Head of Public Relations & Communication", organisation = "Erasmus Student Network · Uludağ",
                    location = "Bursa, Turkey", dates = "Jan 2026 – Jun 2026",
                    bullets = L(
                        "Built an organic social media framework that generated 245,402 impressions and grew the follower base.",
                        "Keyword optimisation, caption copywriting, activity tracking and visual hooks for short-form video (Reels / TikTok).",
                        "Design and video editing with Canva, Figma, CapCut and Photoshop."),
                    tags = L("Social Strategy", "Content", "Figma", "CapCut"),
                },
                new CVEntry
                {
                    heading = "Staff of Public Relations & Communications", organisation = "Erasmus Student Network · Uludağ",
                    location = "Bursa, Turkey", dates = "Sep 2025 – Jan 2026",
                    bullets = L(
                        "Planned social content calendars aligned with brand strategy, reaching 180% follower growth in one month.",
                        "Designed, shot and wrote Reels, carousels, stories and posts in the brand identity."),
                },
                new CVEntry
                {
                    heading = "Data Engineer · Project-Based Internship", organisation = "id/x partners × Rakamin Academy",
                    location = "Remote", dates = "Aug 2025 – Sep 2025",
                    bullets = L(
                        "Engineered a full ELT pipeline from scratch, bringing raw data from separate sources into one system with Microsoft SQL Server and Talend.",
                        "Designed and built a structured data warehouse modelled for BI and analytics.",
                        "Optimised complex SQL queries and stored procedures to automate repeatable data tasks."),
                    tags = L("ELT", "SQL Server", "Talend", "Data Warehouse"),
                },
                new CVEntry
                {
                    heading = "Network Engineer Intern", organisation = "PT. Mastersystem Infotama",
                    location = "Jakarta, Indonesia", dates = "Jun 2022 – Sep 2022",
                    bullets = L(
                        "Engineered and monitored a nationwide Cisco hardware refresh for 40+ branch offices.",
                        "Managed deployment, configuration and turn-up, keeping downtime low for every site.",
                        "Validated post-migration connectivity including OSPF/BGP routing and WAN performance.",
                        "Maintained network documentation, asset inventory and topology updates."),
                    tags = L("Cisco", "OSPF", "BGP", "WAN"),
                },
                new CVEntry
                {
                    heading = "IT Support Specialist Intern", organisation = "PT. Swadharma Duta Data",
                    location = "Jakarta, Indonesia", dates = "Apr 2022 – Jun 2022",
                    bullets = L(
                        "Tier 1/2 NOC support for the BNI Central Office.",
                        "Wireless access point support and weekly reporting."),
                    tags = L("NOC", "Wireless"),
                },
                new CVEntry
                {
                    heading = "Network Engineer Intern", organisation = "PT Info Solusindo Data Utama",
                    location = "Jakarta, Indonesia", dates = "Jan 2022 – Feb 2022",
                    bullets = L(
                        "Rolled out FortiGate 81F firewalls across BRI branches: policies, ACLs, IPsec VPN, IPS, web filter and application control.",
                        "Quality-checked 25+ devices."),
                    tags = L("Fortinet", "IPsec VPN", "Firewall"),
                },
            }
        };

        static CVSection Projects() => new CVSection
        {
            title = "Projects",
            pixelLabel = "PROJECTS",
            station = StationKind.Tree,
            accent = Hex("#FF5C8A"),
            intro = "Things I have built and shipped: what each does, what it runs on, and where to find it.",
            entries = new List<CVEntry>
            {
                new CVEntry
                {
                    heading = "Seyahatify", organisation = "Travel planner",
                    bullets = L("A trip planner that pulls live weather, photos and hotel reviews for any city, next to a checklist you can save and reload."),
                    tags = L("Python", "Streamlit", "SQLite", "SerpApi"),
                    link = "https://seyahatify.streamlit.app/",
                },
                new CVEntry
                {
                    heading = "AlphaTrace", organisation = "Air-tracing alphabet tutor", dates = "May 2026",
                    bullets = L(
                        "Learn to write the alphabet by tracing letters in the air: a webcam tracks your index finger with MediaPipe and checks each stroke across 52 letters, with audio feedback.",
                        "Harris corner detection and OpenCV contour extraction split strokes and junctions in real time."),
                    tags = L("Python", "Flask", "MediaPipe", "OpenCV", "JavaScript"),
                    link = "https://fariszaidannn.github.io/Alphabet-Trace/",
                },
                new CVEntry
                {
                    heading = "3D CV", organisation = "This little world", dates = "Dec 2026",
                    bullets = L("An explorable CV built in Unity: a golden animal walks between glowing trees and rocks, and each one opens a part of my résumé. All content lives in one ScriptableObject."),
                    tags = L("Unity 6", "C#", "URP", "ScriptableObjects"),
                },
            }
        };

        static CVSection Education() => new CVSection
        {
            title = "Education",
            pixelLabel = "EDUCATION",
            station = StationKind.Tree,
            accent = Hex("#4FA3FF"),
            intro = "Teacher training in computer science in Bursa, after a networking & telecommunications track in Indonesia.",
            entries = new List<CVEntry>
            {
                new CVEntry
                {
                    heading = "Computer Teaching & Education Technologies", organisation = "Bursa Uludağ University",
                    location = "Bursa, Turkey", dates = "Present",
                    bullets = L("Teacher training in computer science and teaching technologies, with a focus on AI, data engineering and EdTech."),
                    tags = L("AI", "Data", "EdTech"),
                },
                new CVEntry
                {
                    heading = "Computer Systems Networking & Telecommunications", organisation = "IDN Boarding School",
                    location = "Bogor, Indonesia", dates = "2023",
                    tags = L("Networking", "Telecom"),
                },
            }
        };

        static CVSection Certifications() => new CVSection
        {
            title = "Certifications",
            pixelLabel = "CERTS",
            station = StationKind.Rock,
            accent = Hex("#3DDC97"),
            intro = "Cisco CCNA, TOEFL iBT, and data engineering & analytics credentials.",
            entries = new List<CVEntry>
            {
                new CVEntry { heading = "Certificate of Achievement · Data Engineer PBI", organisation = "id/x partners", dates = "2025" },
                new CVEntry { heading = "Data Analytics Mini Course: Intro to Data Analyst", organisation = "RevoU", dates = "2024" },
                new CVEntry { heading = "TOEFL iBT", organisation = "ETS", dates = "2023", bullets = L("Total score 86 / 120.") },
                new CVEntry { heading = "Cisco CCNA", organisation = "Cisco", dates = "2021" },
            }
        };

        static CVSection Skills() => new CVSection
        {
            title = "Skills & Toolkit",
            pixelLabel = "SKILLS",
            station = StationKind.Rock,
            accent = Hex("#B08CFF"),
            intro = "Data, networks, AI/ML, multimedia and the tools I use every day.",
            entries = new List<CVEntry>
            {
                new CVEntry { heading = "AI / ML", tags = L("Computer Vision", "Keras", "Roboflow", "MediaPipe", "OpenCV", "Data Annotation") },
                new CVEntry { heading = "Data", tags = L("Data Warehousing", "ETL / ELT", "Data Pipelines", "Data Modelling", "SQL Server", "MySQL", "Talend", "Data Migration") },
                new CVEntry { heading = "Networks", tags = L("Routing & Switching", "OSPF", "BGP", "Cisco", "MikroTik", "Fortinet", "Network Monitoring", "Troubleshooting") },
                new CVEntry { heading = "Multimedia", tags = L("Figma", "Canva", "CapCut", "Photoshop", "Social Media Strategy") },
                new CVEntry { heading = "Tools", tags = L("Git", "Claude Code", "Openclaw", "Unity") },
            }
        };

        static CVSection Contact() => new CVSection
        {
            title = "Say hi",
            pixelLabel = "CONTACT",
            station = StationKind.Rock,
            accent = Hex("#2EC4C4"),
            intro = "Open to junior AI/ML and data roles. Click a link to open it.",
            entries = new List<CVEntry>
            {
                new CVEntry { heading = "Portfolio", link = "https://www.fariszaidan.site" },
                new CVEntry { heading = "LinkedIn", link = "https://www.linkedin.com/in/fariszaidan" },
                new CVEntry { heading = "GitHub", link = "https://github.com/fariszaidannn" },
                new CVEntry { heading = "Email", link = "mailto:fariszaidanz@gmail.com" },
            }
        };
    }
}
