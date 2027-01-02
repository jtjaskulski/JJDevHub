# Changelog

## [0.2.2](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.2.1...identity-v0.2.2) (2027-01-02)


### Bug Fixes

* **web:** login and session issues ([b936a51](https://github.com/jtjaskulski/JJDevHub/commit/b936a5141b05c47c752193a8d3bf43ea44459451))
* **web:** login and session issues ([b94393c](https://github.com/jtjaskulski/JJDevHub/commit/b94393c82071d7e3e8101c26045d4ddd8f23ec32))

## [0.2.1](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.2.0...identity-v0.2.1) (2027-01-01)


### Bug Fixes

* **gateway:** load jwt keys from identity port 8080 ([4fe8343](https://github.com/jtjaskulski/JJDevHub/commit/4fe83437ea107879df4e77a4e85b07351ad1431c))

## [0.2.0](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.1.4...identity-v0.2.0) (2026-12-31)


### Features

* **web:** add day-night portfolio home ([7f3480c](https://github.com/jtjaskulski/JJDevHub/commit/7f3480cc1ab8e306ed9eb15ad36311e11b5af5c3))
* **web:** add day-night portfolio home ([d762608](https://github.com/jtjaskulski/JJDevHub/commit/d762608821523ce938bc80ba6f9371c6d4d93085))


### Bug Fixes

* **web:** collect login credentials on the login page ([25d3d62](https://github.com/jtjaskulski/JJDevHub/commit/25d3d62e1031b85504d1ab8893d91d44371f47ac))

## [0.1.4](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.1.3...identity-v0.1.4) (2026-12-27)


### Bug Fixes

* **web:** call the apex gateway from the production bundle ([fe62723](https://github.com/jtjaskulski/JJDevHub/commit/fe62723f063e69c708fc2ee50748c7f1807d87dd))
* **web:** call the apex gateway from the production bundle ([9822d0a](https://github.com/jtjaskulski/JJDevHub/commit/9822d0ab45dd73c6b65e51bb30a5aa373fe39a10))

## [0.1.3](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.1.2...identity-v0.1.3) (2026-12-27)


### Bug Fixes

* **identity:** reject pem path that is a directory ([6e434d3](https://github.com/jtjaskulski/JJDevHub/commit/6e434d34629653810f1c01e9f638215f4849117f))
* **identity:** reject pem path that is a directory ([dcf7398](https://github.com/jtjaskulski/JJDevHub/commit/dcf739809041935416f46be1a03cf366d36098e7))

## [0.1.2](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.1.1...identity-v0.1.2) (2026-12-27)


### Bug Fixes

* **infra:** drop stale glibc pin after base image rebuild ([16f3383](https://github.com/jtjaskulski/JJDevHub/commit/16f338356eff96b5853d448ed22f2b549bc6af0f))

## [0.1.1](https://github.com/jtjaskulski/JJDevHub/compare/identity-v0.1.0...identity-v0.1.1) (2026-12-23)


### Bug Fixes

* **cicd:** queue main releases and register service images ([5214e7e](https://github.com/jtjaskulski/JJDevHub/commit/5214e7e325a4dc97b64e4b3e6e9c22c6c0339d2c))
* **cicd:** queue main releases and register service images ([a2e0e4e](https://github.com/jtjaskulski/JJDevHub/commit/a2e0e4efcebf7b0c7ef67af19c944de0383f0560))

## 0.1.0 (2026-12-22)


### Features

* **identity:** add accounts and one-time invites ([b9981f3](https://github.com/jtjaskulski/JJDevHub/commit/b9981f33bce7c9c3133b15bd7249a4690678302b))
* **identity:** add accounts and one-time invites ([bd37ed5](https://github.com/jtjaskulski/JJDevHub/commit/bd37ed57d54280a3726e1d8741c348db0d6a69f2))
* **identity:** issue tokens with authorization code and pkce. ([a256fcc](https://github.com/jtjaskulski/JJDevHub/commit/a256fcc496c1ba56c823eaefb739033ec42129ad))
* **identity:** issue tokens with authorization code and pkce. ([957a8d0](https://github.com/jtjaskulski/JJDevHub/commit/957a8d0b2119c107f4c6cf0f0e59fc377f8488e4))
* **identity:** record append-only owner audit ([ff4d24c](https://github.com/jtjaskulski/JJDevHub/commit/ff4d24cdb6876f559a0239ec96e97e10e15547ba))
* **identity:** record append-only owner audit ([4d0750d](https://github.com/jtjaskulski/JJDevHub/commit/4d0750de278607fcd3293f22115dd343da17d6fb))
* **identity:** register a student through the learning saga ([74c153a](https://github.com/jtjaskulski/JJDevHub/commit/74c153a8c30f53822362c7b13a7e426fbfbe00e3))
* **identity:** register a student through the learning saga ([1d2399e](https://github.com/jtjaskulski/JJDevHub/commit/1d2399e32d74852ba847b4857d869f26b647403c))
* **learning:** require jwt policies for catalog access ([3b576ed](https://github.com/jtjaskulski/JJDevHub/commit/3b576ede1fdb550818200383be9e38bff867f485))
* **learning:** require jwt policies for catalog access ([7f1758a](https://github.com/jtjaskulski/JJDevHub/commit/7f1758a3b7541f324251e56d5ae421545058d1dc))
* **web:** sign in with authorization code PKCE ([05fa034](https://github.com/jtjaskulski/JJDevHub/commit/05fa0342df070f173ec6c142960ff0e77b4b37d2))
* **web:** sign in with authorization code PKCE ([3a9dcfa](https://github.com/jtjaskulski/JJDevHub/commit/3a9dcfa900d1df196bdc089efb71bd89aefe1250))


### Bug Fixes

* **identity:** corrected logs to omit email ([6e974fd](https://github.com/jtjaskulski/JJDevHub/commit/6e974fd5b4a960b2a4807ac979516e0f06184489))
