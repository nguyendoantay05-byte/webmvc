const fs = require('node:fs');
const net = require('node:net');
const path = require('node:path');
const { spawn } = require('node:child_process');

const rootDir = path.join(__dirname, '..');
const serverEntry = path.join(rootDir, 'src', 'server.js');
const watchDirectories = ['backend', 'frontend', 'src', 'public']
  .map((directory) => path.join(rootDir, directory))
  .filter((directory) => fs.existsSync(directory));

let childProcess = null;
let fixedPort = null;
let isShuttingDown = false;
let restartTimer = null;
let isRestarting = false;

function log(message) {
  console.log(`[dev] ${message}`);
}

function delay(milliseconds) {
  return new Promise((resolve) => {
    setTimeout(resolve, milliseconds);
  });
}

function isIgnorablePath(fileName = '') {
  const normalized = String(fileName).replace(/\\/g, '/');

  return (
    !normalized ||
    normalized.endsWith('.db') ||
    normalized.endsWith('.tmp') ||
    normalized.endsWith('.swp') ||
    normalized.endsWith('~')
  );
}

async function isPortAvailable(port) {
  return new Promise((resolve, reject) => {
    const tester = net.createServer();

    tester.once('error', (error) => {
      if (error.code === 'EADDRINUSE') {
        resolve(false);
        return;
      }

      reject(error);
    });

    tester.listen(port, () => {
      tester.close(() => resolve(true));
    });
  });
}

async function findAvailablePort(startPort = 3000, attempts = 20) {
  for (let offset = 0; offset <= attempts; offset += 1) {
    const port = startPort + offset;

    if (await isPortAvailable(port)) {
      return port;
    }
  }

  throw new Error(`Không tìm được cổng trống trong khoảng ${startPort}-${startPort + attempts}.`);
}

function spawnServer() {
  const buildId = Date.now().toString();

  childProcess = spawn(process.execPath, [serverEntry], {
    cwd: rootDir,
    stdio: 'inherit',
    env: {
      ...process.env,
      PORT: String(fixedPort),
      DEV_RELOAD: '1',
      DEV_BUILD_ID: buildId,
    },
  });

  childProcess.once('exit', (code, signal) => {
    if (isShuttingDown || isRestarting) {
      return;
    }

    log(`Server đã dừng${code !== null ? ` với mã ${code}` : ''}${signal ? ` (${signal})` : ''}.`);
  });
}

async function stopServer() {
  const currentChild = childProcess;

  if (!currentChild || currentChild.exitCode !== null || currentChild.killed) {
    return;
  }

  await new Promise((resolve) => {
    let settled = false;

    const finish = () => {
      if (settled) {
        return;
      }

      settled = true;
      resolve();
    };

    currentChild.once('exit', finish);
    currentChild.kill('SIGTERM');

    setTimeout(() => {
      if (currentChild.exitCode === null && !currentChild.killed) {
        currentChild.kill('SIGKILL');
      }

      finish();
    }, 2000);
  });
}

async function restartServer(reason) {
  if (isShuttingDown) {
    return;
  }

  isRestarting = true;
  log(`Phát hiện thay đổi ở ${reason}, đang khởi động lại server...`);
  await stopServer();
  await delay(250);
  spawnServer();
  isRestarting = false;
}

function scheduleRestart(reason) {
  if (isShuttingDown) {
    return;
  }

  clearTimeout(restartTimer);
  restartTimer = setTimeout(() => {
    restartServer(reason).catch((error) => {
      log(`Không thể khởi động lại server: ${error.message}`);
    });
  }, 150);
}

function setupWatchers() {
  const watchers = watchDirectories.map((directory) => {
    const watcher = fs.watch(directory, { recursive: true }, (_eventType, fileName) => {
      if (isIgnorablePath(fileName)) {
        return;
      }

      const relativePath = path.relative(rootDir, path.join(directory, String(fileName)));
      scheduleRestart(relativePath);
    });

    watcher.on('error', (error) => {
      log(`Watcher lỗi ở ${directory}: ${error.message}`);
    });

    return watcher;
  });

  return () => {
    for (const watcher of watchers) {
      watcher.close();
    }
  };
}

async function main() {
  fixedPort = await findAvailablePort(Number(process.env.PORT || 3000));
  log(`Chế độ dev đang theo dõi thay đổi file. Server sẽ dùng cố định cổng ${fixedPort}.`);
  spawnServer();
  const closeWatchers = setupWatchers();

  async function cleanupAndExit(exitCode = 0) {
    if (isShuttingDown) {
      return;
    }

    isShuttingDown = true;
    clearTimeout(restartTimer);
    closeWatchers();
    await stopServer();
    process.exit(exitCode);
  }

  process.on('SIGINT', () => {
    cleanupAndExit(0);
  });

  process.on('SIGTERM', () => {
    cleanupAndExit(0);
  });
}

main().catch((error) => {
  console.error(`[dev] ${error.message}`);
  process.exit(1);
});
