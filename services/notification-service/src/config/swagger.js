
const swaggerJsdoc = require('swagger-jsdoc');

const options = {
    definition: {
        openapi: '3.0.0',
        info: {
            title: 'ParkEase Notification Service API',
            version: '1.0.0',
            description: 'API documentation for the ParkEase Notification Service',
        },
        servers: [
            {
                url: 'http://localhost:3005',
                description: 'Local development server',
            },
        ],
    },
    apis: ['./src/app.js', './src/routes/*.js'],
};

const swaggerSpec = swaggerJsdoc(options);

module.exports = swaggerSpec;
