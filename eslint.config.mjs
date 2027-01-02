import config from '@paper-math/config/eslint';
import { globalIgnores } from 'eslint/config';

// Each worktree has its own branch, so it is checked from its own folder.
export default [globalIgnores(['.claude/worktrees/']), ...config];
