# TODOs for giraf-core-v2

This file lists the TODOs for future groups working on the Core application of GIRAF. If you review or resolve any TODOs below please delete it from the list to prevent future developers from doing the same work as you.

## API TODO

- Create better error messages / feedback for requesters as many services and endpoints simply throw a HTTP status code and no explanation. `ImageService` can be used as inspiration on service functions using `ProblemHttpResult`, which allows returning different status codes with messages.
- Create further integration tests for the endpoints, but especially `NonCitizen` and `Image` endpoints as they currently have none.
- Update tests, where relevant, to use a mock database or something similar, which can represent the relations of the actual database. The current in-memory database cannot do this, and therefore does not ensure proper testing.
- The `DeleteImageAsync` endpoint and related service needs to be finalized with logic allowing Citizens or their guardians to delete their personal images. Teachers should be able to delete images related to their classes, and admins need to be able to delete images related to their organization. Furthermore, a decision with Foodplanner should be made as to who can delete Foodplanner images (currently only Superadmin).
- There should be an image endpoint and service which accepts a list of ticket ids and returns those to the requester. This should of course also include relevant checks as to not show images to unpermitted requesters.
- Input sanitization should be created and included wherever it may be relevant, as it currently does not exist and if it does it is very simple. (EF Core constraints such as `[Email]` is not very specific and only asserts a '@' and '.' are included.)
- TODO comments throughout the project should be reviewed and resolved or deleted. These mostly include minor corrections, optimizations, or if try/catch should potentially be used instead on database interactions.
- Look further into the auth implemented (see `docs/docs.md`)
- Look at the enums used in services and remove duplications. (Maybe factor common responese into its own enum so `NotFound`, `Success` etc. is not in multiple service enums.)
- Align with FP, VTA, and AI on whether images can be send in a more effective way between applications, since Base64 isn't very effective.

## Minor TODO

- Review the naming conventions in `README.Naming.MD` and possibly simplify them if necessary. The repository currently does not strictly follow these rules, which makes them less useful. In case of change remember to update `docs.md` as well.
