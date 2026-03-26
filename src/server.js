const backendServer = require('../backend/src/server');

if (require.main === module) {
  backendServer.startServer();
}

module.exports = backendServer;
