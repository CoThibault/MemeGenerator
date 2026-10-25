# Dependency selection

Prefer popular, actively maintained open-source libraries that solve the actual need over recreating equivalent functionality or wrappers. Native functionality is fine when sufficient, but there is no native-first rule overriding useful maintained permissive libraries.

Limit new dependencies to the approved permissive licenses MIT, BSD, and Apache 2.0. Any new dependency under a license outside this accepted set requires a user decision before adoption. Verify the actual selected version, its license, and relevant transitive constraints at selection time. These licenses still carry obligations; do not claim zero legal obligations.

Respect explicitly selected project components rather than silently replacing them because their license has a different name. Record any relevant license assessment with the project decision. Choose dependencies for a real need within the requested scope, not speculative future work.
