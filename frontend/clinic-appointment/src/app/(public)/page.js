import fs from "node:fs";
import path from "node:path";
import Hero from "@/components/home/Hero";
import OurDoctors from "@/components/home/OurDoctors";

export default function LandingPage() {
  const publicDir = path.join(process.cwd(), "public");
  const hasIntroVideo = fs.existsSync(path.join(publicDir, "media", "intro.mp4"));
  const hasWaveSvg = fs.existsSync(
    path.join(publicDir, "images", "wave-bottom.svg")
  );
  const hasHeartbeatSvg = fs.existsSync(
    path.join(publicDir, "images", "heartbeat-line.svg")
  );
  const hasCloudsPng = fs.existsSync(path.join(publicDir, "images", "clouds.png"));

  return (
    <main>
      <Hero
        hasIntroVideo={hasIntroVideo}
        hasWaveSvg={hasWaveSvg}
        hasHeartbeatSvg={hasHeartbeatSvg}
        hasCloudsPng={hasCloudsPng}
      />
      <OurDoctors />
    </main>
  );
}
