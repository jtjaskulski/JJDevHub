import { ProfileCreate } from "./ProfileCreate";
import { ProjectCreate } from "./ProjectCreate";
import { SkillCreate } from "./SkillCreate";
import { TextCreate } from "./TextCreate";

type CvCreateProps = {
  hasProfile: boolean;
  onCreated: () => Promise<void>;
};

export function CvCreate({ hasProfile, onCreated }: CvCreateProps) {
  return (
    <>
      {hasProfile ? null : <ProfileCreate onCreated={onCreated} />}
      <TextCreate path="/cv/positions" titleKey="cv.positions" onCreated={onCreated} />
      <TextCreate path="/cv/educations" titleKey="cv.educations" onCreated={onCreated} />
      <TextCreate path="/cv/activities" titleKey="cv.activities" onCreated={onCreated} />
      <TextCreate path="/cv/languages" titleKey="cv.languages" onCreated={onCreated} />
      <ProjectCreate onCreated={onCreated} />
      <SkillCreate onCreated={onCreated} />
    </>
  );
}
