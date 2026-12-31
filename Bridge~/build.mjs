import { build } from "esbuild";
import { fileURLToPath } from "node:url";
import path from "node:path";

const root = path.dirname(fileURLToPath(import.meta.url));
const portals = "../Runtime/Platforms/Portals/Plugins/WebGL";
const targets = {
  yandex: { platform: "YandexPlatform", outfile: "../Runtime/Platforms/YandexGames/Plugins/WebGL/elorasdk.yandex.jspre" },
  youtube: { platform: "YouTubePlatform", outfile: "../Runtime/Platforms/YouTubePlayables/Plugins/WebGL/elorasdk.youtube.jspre" },
  crazygames: { platform: "CrazyGamesPlatform", outfile: `${portals}/elorasdk.crazygames.jspre` },
  poki: { platform: "PokiPlatform", outfile: `${portals}/elorasdk.poki.jspre` },
  gamedistribution: { platform: "GameDistributionPlatform", outfile: `${portals}/elorasdk.gamedistribution.jspre` },
  y8: { platform: "Y8Platform", outfile: `${portals}/elorasdk.y8.jspre` },
  lagged: { platform: "LaggedPlatform", outfile: `${portals}/elorasdk.lagged.jspre` },
  msn: { platform: "MsnPlatform", outfile: `${portals}/elorasdk.msn.jspre` },
  xiaomi: { platform: "XiaomiPlatform", outfile: `${portals}/elorasdk.xiaomi.jspre` },
  facebook: { platform: "FacebookPlatform", outfile: `${portals}/elorasdk.facebook.jspre` },
  playgama: { platform: "PlaygamaPlatform", outfile: `${portals}/elorasdk.playgama.jspre` },
  telegram: { platform: "TelegramPlatform", outfile: `${portals}/elorasdk.telegram.jspre` },
  eloragames: { platform: "EloraGamesPlatform", outfile: `${portals}/elorasdk.eloragames.jspre` },
};

const requested = process.argv.slice(2);
const names = requested.length > 0 ? requested : Object.keys(targets);

for (const name of names) {
  const target = targets[name];

  if (target === undefined) {
    throw new Error(`Unknown bridge target: ${name}`);
  }

  await build({
    stdin: {
      contents: `import { install } from "./src/core/bridge";\nimport { ${target.platform} } from "./src/platforms/${name}";\ninstall(new ${target.platform}());`,
      resolveDir: root,
      loader: "ts",
    },
    bundle: true,
    format: "iife",
    target: "es2017",
    outfile: path.join(root, target.outfile),
    legalComments: "none",
    logLevel: "warning",
  });
}
