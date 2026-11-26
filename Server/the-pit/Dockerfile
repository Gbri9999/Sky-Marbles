FROM node:24-alpine
WORKDIR /app
COPY package.json server.mjs ./
RUN mkdir /app/data && chown node:node /app/data
USER node
ENV PORT=8080 DB_PATH=/app/data/pit.sqlite
EXPOSE 8080
CMD ["node", "server.mjs"]
